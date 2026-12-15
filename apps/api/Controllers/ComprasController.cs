using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Finance;
using P11.Api.Models.Operations;
using P11.Api.Models.Projects;
using P11.Api.Services;
using P11.Api.Services.Auth;
using P11.Api.Services.Files;
using P11.Api.Services.Finance;
using P11.Api.Services.Notifications;
using P11.Api.Services.Operations;
using P11.Api.Services.Projects;

namespace P11.Api.Controllers;

/// <summary>CU «Registrar compra del ganado» y «Registrar traslado del ganado» (RNF-11), a cargo del analista.</summary>
[ApiController]
[Route("api/compras")]
[Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class ComprasController(
    AppDbContext db, AccesoProyectos acceso, RegistroEvidencias evidencias, LibroDinero libro, ControlGanado control,
    GestorCicloProyecto ciclo, Notificador notificador, TimeProvider reloj) : ControllerBase
{
    /// <summary>Proyectos financiados que están comprando o trasladando.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ComprasProyectoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ComprasProyectoDto>>> Listar(CancellationToken ct)
    {
        var proyectos = await db.Proyectos.Where(p => p.Estado == EstadoProyecto.EnCompraYTraslado).OrderBy(p => p.Nombre).ToListAsync(ct);
        var lista = new List<ComprasProyectoDto>();
        foreach (var p in proyectos)
        {
            var lotes = await db.Lotes.Where(l => l.ProyectoId == p.Id).OrderBy(l => l.FechaCompra).ToListAsync(ct);
            lista.Add(new(ProyectoResumenDto.CrearDesde(p), await libro.CalcularSaldoAsync(p.Id, ct), await control.CalcularAsync(p.Id, ct),
                lotes.Select(LoteDto.CrearDesde).ToList()));
        }
        return lista;
    }

    /// <summary>Registra una compra con su factura. No puede costar más que el saldo ni, en engorde, pasar las cabezas declaradas (409).</summary>
    [HttpPost("{proyectoId:guid}/lotes")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<LoteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoteDto>> RegistrarCompra(Guid proyectoId, [FromForm] CompraRequest req, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerEnEstadoAsync(proyectoId, User, "registrar una compra", ct, EstadoProyecto.EnCompraYTraslado);
        ValidarNoFutura(req.FechaCompra!.Value, nameof(req.FechaCompra));
        await libro.ValidarSaldoAsync(proyectoId, req.CostoTotalBs, ct);
        // En lechería no hay tope: VacasEnOrdeno son las que el productor ya tiene, la compra amplía el hato.
        if (proyecto is ProyectoEngorde engorde)
        {
            var compradas = await db.Lotes.Where(l => l.ProyectoId == proyectoId).SumAsync(l => l.CantidadCabezas, ct);
            if (compradas + req.CantidadCabezas > engorde.CantidadAnimales)
                throw new ReglaNegocioException($"El proyecto declaró {engorde.CantidadAnimales} cabezas y ya se compraron {compradas}: "
                    + $"quedan {engorde.CantidadAnimales - compradas} por comprar.");
        }

        var factura = await evidencias.GuardarAsync(req.Factura, nameof(req.Factura), TipoDocumento.FacturaCompra, proyectoId, User.ObtenerIdUsuario(), ct);
        var lote = new LoteGanado
        {
            ProyectoId = proyectoId, FechaCompra = req.FechaCompra.Value, Proveedor = req.Proveedor.Trim(), CantidadCabezas = req.CantidadCabezas,
            PesoPromedioKg = req.PesoPromedioKg, CostoTotalBs = req.CostoTotalBs, Caravanas = req.Caravanas.Trim(), FacturaId = factura.Id,
            CorreoRegistrador = User.ObtenerCorreo(), FechaRegistro = reloj.GetUtcNow(),
        };
        db.Lotes.Add(lote);
        libro.Registrar(proyectoId, TipoMovimiento.CompraGanado, lote.CostoTotalBs, $"Compra de {lote.CantidadCabezas} cabezas a {lote.Proveedor}");
        await db.SaveChangesAsync(ct);
        await notificador.AvisarInversionistasAsync(proyectoId, (canal, _) => new AvisoNovedad(canal, proyecto.Nombre, "se compró ganado",
            $"Se compraron {lote.CantidadCabezas} cabezas por {FormatoBolivia.FormatearBolivianos(lote.CostoTotalBs)}."), ct);
        return Created($"/api/compras/{proyectoId}/lotes", LoteDto.CrearDesde(lote));
    }

    /// <summary>Registra un viaje con su guía GMA. Sin guía, o con la guía vencida, no se guarda (RNF-11).</summary>
    [HttpPost("lotes/{loteId:guid}/traslados")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<LoteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoteDto>> RegistrarTraslado(Guid loteId, [FromForm] TrasladoRequest req, CancellationToken ct)
    {
        var lote = await db.Lotes.FirstOrDefaultAsync(l => l.Id == loteId, ct) ?? throw new NoEncontradoException("No encontramos la compra.");
        var proyecto = await acceso.ObtenerEnEstadoAsync(lote.ProyectoId, User, "registrar un traslado", ct, EstadoProyecto.EnCompraYTraslado);
        ValidarNoFutura(req.FechaLlegada!.Value, nameof(req.FechaLlegada));
        var numero = req.NumeroGuia.Trim();
        if (await db.Traslados.AnyAsync(t => t.NumeroGuia == numero, ct)) throw new DatoInvalidoException(nameof(req.NumeroGuia), "Esa guía ya se usó en otro traslado.");
        if (req.FechaSalida < lote.FechaCompra) throw new DatoInvalidoException(nameof(req.FechaSalida), "La salida no puede ser antes que la compra.");

        // Primero las reglas, después el archivo: un traslado que no vale no deja una guía guardada.
        var datos = CrearTraslado(req, loteId, numero, Guid.Empty);
        if (datos.ObtenerErrorGuia() is { } error) throw new ReglaNegocioException(error);
        var guia = await evidencias.GuardarAsync(req.Guia, nameof(req.Guia), TipoDocumento.GuiaMovimiento, lote.ProyectoId, User.ObtenerIdUsuario(), ct);
        var traslado = CrearTraslado(req, loteId, numero, guia.Id);
        lote.AgregarTraslado(traslado);
        await db.SaveChangesAsync(ct);
        await notificador.AvisarInversionistasAsync(lote.ProyectoId, (canal, _) => new AvisoNovedad(canal, proyecto.Nombre, "el ganado llegó al predio",
            $"Llegaron {traslado.CabezasRecibidas} cabezas con la guía {traslado.NumeroGuia}."), ct);
        return Created($"/api/compras/{lote.ProyectoId}/lotes", LoteDto.CrearDesde(lote));
    }

    /// <summary>Empieza el ciclo productivo: exige al menos una compra y que todas hayan llegado.</summary>
    [HttpPost("{proyectoId:guid}/iniciar")]
    [ProducesResponseType<ProyectoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProyectoDto>> IniciarEjecucion(Guid proyectoId, CancellationToken ct)
    {
        await acceso.ObtenerEnEstadoAsync(proyectoId, User, "iniciar la ejecución", ct, EstadoProyecto.EnCompraYTraslado);
        var lotes = await db.Lotes.Where(l => l.ProyectoId == proyectoId).ToListAsync(ct);
        if (lotes.Count == 0) throw new ReglaNegocioException("Primero registra la compra del ganado.");
        if (lotes.Any(l => !l.TrasladoCompleto)) throw new ReglaNegocioException("Hay compras con cabezas sin trasladar.");
        if (lotes.Sum(l => l.CabezasRecibidas) == 0) throw new ReglaNegocioException("No llegó ninguna cabeza al predio.");
        var proyecto = await ciclo.EjecutarAsync(new IniciarEjecucionProyecto(proyectoId, User.ObtenerCorreo(), $"Llegaron {lotes.Sum(l => l.CabezasRecibidas)} cabezas."), ct);
        return ProyectoDto.CrearDesde(proyecto!);
    }

    private TrasladoGanado CrearTraslado(TrasladoRequest req, Guid loteId, string numero, Guid guiaId) => new()
    {
        LoteId = loteId, NumeroGuia = numero, FechaEmisionGuia = req.FechaEmisionGuia!.Value, FechaVencimientoGuia = req.FechaVencimientoGuia!.Value,
        Origen = req.Origen.Trim(), Destino = req.Destino.Trim(), FechaSalida = req.FechaSalida!.Value, FechaLlegada = req.FechaLlegada!.Value,
        CabezasEnviadas = req.CabezasEnviadas, CabezasRecibidas = req.CabezasRecibidas, GuiaDocumentoId = guiaId,
        CorreoRegistrador = User.ObtenerCorreo(), FechaRegistro = reloj.GetUtcNow(),
    };

    private void ValidarNoFutura(DateOnly fecha, string campo)
    {
        if (fecha > HoraLocal.ObtenerDia(reloj.GetUtcNow())) throw new DatoInvalidoException(campo, "La fecha no puede ser futura.");
    }
}
