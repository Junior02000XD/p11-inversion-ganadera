using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Finance;
using P11.Api.Models.Projects;
using P11.Api.Models.Settlements;
using P11.Api.Services;
using P11.Api.Services.Auth;
using P11.Api.Services.Files;
using P11.Api.Services.Finance;
using P11.Api.Services.Operations;
using P11.Api.Services.Projects;
using P11.Api.Services.Settlements;

namespace P11.Api.Controllers;

/// <summary>CU «Liquidar proyecto», parte del productor (RF-23): gastos y ventas con comprobante, y cierre del ciclo.</summary>
[ApiController]
[Route("api/cuentas")]
[Authorize(Roles = $"{Roles.Productor},{Roles.Administrador}")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class CuentasController(
    AppDbContext db, AccesoProyectos acceso, RegistroEvidencias evidencias, LibroDinero libro, ControlGanado control,
    GestorLiquidaciones liquidaciones, GestorCicloProyecto ciclo, TimeProvider reloj) : ControllerBase
{
    private static readonly EstadoProyecto[] ConCuentas =
        [EstadoProyecto.EnEjecucion, EstadoProyecto.Vendido, EstadoProyecto.EnLiquidacion, EstadoProyecto.Liquidado];

    /// <summary>Las cuentas de mis proyectos en ejecución o ya vendidos.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CuentasDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CuentasDto>>> Listar(CancellationToken ct)
    {
        var proyectos = await acceso.ConsultarVisibles(User).Where(p => ConCuentas.Contains(p.Estado)).OrderBy(p => p.Nombre).ToListAsync(ct);
        var lista = new List<CuentasDto>();
        foreach (var p in proyectos) lista.Add(await CrearDtoAsync(p, ct));
        return lista;
    }

    /// <summary>Registra un gasto con su comprobante. No puede superar el saldo del proyecto (409).</summary>
    [HttpPost("{proyectoId:guid}/gastos")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<CuentasDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentasDto>> RegistrarGasto(Guid proyectoId, [FromForm] GastoRequest req, CancellationToken ct)
    {
        var proyecto = await EnEjecucionAsync(proyectoId, "registrar un gasto", ct);
        ValidarNoFutura(req.Fecha!.Value);
        await libro.ValidarSaldoAsync(proyectoId, req.MontoBs, ct);
        var comprobante = await evidencias.GuardarAsync(req.Comprobante, nameof(req.Comprobante), TipoDocumento.ComprobanteGasto, proyectoId, User.ObtenerIdUsuario(), ct);
        var gasto = new GastoProyecto
        {
            ProyectoId = proyectoId, Categoria = req.Categoria!.Value, Fecha = req.Fecha.Value, Descripcion = req.Descripcion.Trim(), MontoBs = req.MontoBs,
            ComprobanteId = comprobante.Id, CorreoRegistrador = User.ObtenerCorreo(), FechaRegistro = reloj.GetUtcNow(),
        };
        db.Gastos.Add(gasto);
        libro.Registrar(proyectoId, TipoMovimiento.Gasto, gasto.MontoBs, gasto.Descripcion);
        await db.SaveChangesAsync(ct);
        return Created($"/api/cuentas/{proyectoId}", await CrearDtoAsync(proyecto, ct));
    }

    /// <summary>Registra una venta con su factura. No se venden más cabezas de las que hay (400).</summary>
    [HttpPost("{proyectoId:guid}/ventas")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<CuentasDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentasDto>> RegistrarVenta(Guid proyectoId, [FromForm] VentaRequest req, CancellationToken ct)
    {
        var proyecto = await EnEjecucionAsync(proyectoId, "registrar una venta", ct);
        ValidarNoFutura(req.Fecha!.Value);
        if (req.Tipo == TipoVenta.Leche && proyecto.Linea != LineaProductiva.Lecheria)
            throw new DatoInvalidoException(nameof(req.Tipo), "Un proyecto de engorde no vende leche.");
        if (req.Tipo == TipoVenta.Ganado)
        {
            var vivas = (await control.CalcularAsync(proyectoId, ct)).Vivas;
            if (req.Cantidad % 1 != 0 || req.Cantidad > vivas)
                throw new DatoInvalidoException(nameof(req.Cantidad), $"En el predio hay {vivas} cabezas: indica un número entero que no las supere.");
        }
        var factura = await evidencias.GuardarAsync(req.Factura, nameof(req.Factura), TipoDocumento.FacturaVenta, proyectoId, User.ObtenerIdUsuario(), ct);
        var venta = new VentaProyecto
        {
            ProyectoId = proyectoId, Tipo = req.Tipo!.Value, Fecha = req.Fecha.Value, Comprador = req.Comprador.Trim(), Cantidad = req.Cantidad,
            MontoBs = req.MontoBs, NumeroFactura = req.NumeroFactura.Trim(), FacturaId = factura.Id,
            CorreoRegistrador = User.ObtenerCorreo(), FechaRegistro = reloj.GetUtcNow(),
        };
        db.Ventas.Add(venta);
        libro.Registrar(proyectoId, TipoMovimiento.Venta, venta.MontoBs, $"Venta a {venta.Comprador}", venta.NumeroFactura);
        await db.SaveChangesAsync(ct);
        return Created($"/api/cuentas/{proyectoId}", await CrearDtoAsync(proyecto, ct));
    }

    /// <summary>Anula un gasto con su motivo: no se borra, se agrega el movimiento contrario (RNF-03).</summary>
    [HttpPost("{proyectoId:guid}/gastos/{id:guid}/anular")]
    [ProducesResponseType<CuentasDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentasDto>> AnularGasto(Guid proyectoId, Guid id, TextoRequest req, CancellationToken ct)
    {
        var proyecto = await EnEjecucionAsync(proyectoId, "anular un gasto", ct);
        var gasto = await db.Gastos.FirstOrDefaultAsync(g => g.Id == id && g.ProyectoId == proyectoId, ct) ?? throw new NoEncontradoException("No encontramos el gasto.");
        gasto.Anular(req.Texto.Trim(), reloj.GetUtcNow());
        libro.Registrar(proyectoId, TipoMovimiento.AnulacionGasto, gasto.MontoBs, $"Anulado: {gasto.Descripcion}");
        await db.SaveChangesAsync(ct);
        return await CrearDtoAsync(proyecto, ct);
    }

    /// <summary>Anula una venta con su motivo (RNF-03). No puede dejar el saldo en negativo.</summary>
    [HttpPost("{proyectoId:guid}/ventas/{id:guid}/anular")]
    [ProducesResponseType<CuentasDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentasDto>> AnularVenta(Guid proyectoId, Guid id, TextoRequest req, CancellationToken ct)
    {
        var proyecto = await EnEjecucionAsync(proyectoId, "anular una venta", ct);
        var venta = await db.Ventas.FirstOrDefaultAsync(v => v.Id == id && v.ProyectoId == proyectoId, ct) ?? throw new NoEncontradoException("No encontramos la venta.");
        await libro.ValidarSaldoAsync(proyectoId, venta.MontoBs, ct);
        venta.Anular(req.Texto.Trim(), reloj.GetUtcNow());
        libro.Registrar(proyectoId, TipoMovimiento.AnulacionVenta, venta.MontoBs, $"Anulada: factura {venta.NumeroFactura}", venta.NumeroFactura);
        await db.SaveChangesAsync(ct);
        return await CrearDtoAsync(proyecto, ct);
    }

    /// <summary>Cierra el ciclo y entrega las cuentas. Todo animal tiene que estar vendido o justificado (409).</summary>
    [HttpPost("{proyectoId:guid}/cerrar-ciclo")]
    [ProducesResponseType<CuentasDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentasDto>> CerrarCiclo(Guid proyectoId, CancellationToken ct)
    {
        var proyecto = await EnEjecucionAsync(proyectoId, "cerrar el ciclo", ct);
        if (await liquidaciones.ObtenerPendienteParaVenderAsync(proyectoId, ct) is { } falta) throw new ReglaNegocioException(falta);
        await ciclo.EjecutarAsync(new DeclararProyectoVendido(proyectoId, User.ObtenerCorreo(), "Ciclo cerrado: ventas y gastos entregados."), ct);
        return await CrearDtoAsync(proyecto, ct);
    }

    private Task<ProyectoGanadero> EnEjecucionAsync(Guid id, string accion, CancellationToken ct) =>
        acceso.ObtenerEnEstadoAsync(id, User, accion, ct, EstadoProyecto.EnEjecucion);

    private void ValidarNoFutura(DateOnly fecha)
    {
        if (fecha > HoraLocal.ObtenerDia(reloj.GetUtcNow())) throw new DatoInvalidoException("Fecha", "La fecha no puede ser futura.");
    }

    private async Task<CuentasDto> CrearDtoAsync(ProyectoGanadero p, CancellationToken ct)
    {
        var ventas = await db.Ventas.Where(v => v.ProyectoId == p.Id).OrderBy(v => v.Fecha).ToListAsync(ct);
        var gastos = await db.Gastos.Where(g => g.ProyectoId == p.Id).OrderBy(g => g.Fecha).ToListAsync(ct);
        // Si el analista devolvió las cuentas, el motivo es el de la última devolución.
        var devolucion = p.Estado != EstadoProyecto.EnEjecucion ? null : await db.HistorialProyectos
            .Where(h => h.ProyectoId == p.Id && h.EstadoNuevo == EstadoProyecto.EnEjecucion && h.EstadoAnterior != EstadoProyecto.EnCompraYTraslado)
            .OrderByDescending(h => h.Fecha).Select(h => h.Motivo).FirstOrDefaultAsync(ct);
        var pendiente = p.Estado == EstadoProyecto.EnEjecucion ? await liquidaciones.ObtenerPendienteParaVenderAsync(p.Id, ct) : null;
        return new CuentasDto(ProyectoResumenDto.CrearDesde(p), await libro.CalcularSaldoAsync(p.Id, ct), await control.CalcularAsync(p.Id, ct),
            pendiente, devolucion, ventas.Select(VentaDto.CrearDesde).ToList(), gastos.Select(GastoDto.CrearDesde).ToList());
    }
}
