using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Projects;
using P11.Api.Models.Settlements;
using P11.Api.Services.Auth;
using P11.Api.Services.Projects;
using P11.Api.Services.Settlements;

namespace P11.Api.Controllers;

/// <summary>CU «Liquidar proyecto»: el analista calcula, aprueba y responde reclamos; el inversionista da conformidad o reclama (RF-23 a RF-25).</summary>
[ApiController]
[Route("api/liquidaciones")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class LiquidacionesController(
    AppDbContext db, AccesoProyectos acceso, GestorLiquidaciones gestor, OtpService otp, UserManager<Usuario> usuarios) : ControllerBase
{
    private const string Equipo = $"{Roles.Analista},{Roles.Administrador}";
    private const string Cobradores = $"{Roles.Inversionista},{Roles.Administrador}";

    // ---- Analista ----

    /// <summary>Proyectos vendidos, en liquidación o liquidados, con la cuenta de hoy.</summary>
    [HttpGet]
    [Authorize(Roles = Equipo)]
    [ProducesResponseType<IReadOnlyList<ProyectoPorLiquidarDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProyectoPorLiquidarDto>>> Listar(CancellationToken ct)
    {
        var proyectos = await db.Proyectos
            .Where(p => p.Estado == EstadoProyecto.Vendido || p.Estado == EstadoProyecto.EnLiquidacion || p.Estado == EstadoProyecto.Liquidado)
            .OrderBy(p => p.Estado == EstadoProyecto.Liquidado).ThenBy(p => p.Nombre).ToListAsync(ct);
        var lista = new List<ProyectoPorLiquidarDto>();
        foreach (var p in proyectos)
        {
            var vigente = await gestor.ObtenerVigenteAsync(p.Id, ct);
            lista.Add(new(ProyectoResumenDto.CrearDesde(p), vigente is null ? null : await CrearDtoAsync(vigente, p, null, ct),
                CrearCalculoDto(p, await gestor.CalcularAsync(p, ct))));
        }
        return lista;
    }

    /// <summary>RF-23: calcula y guarda la liquidación de un proyecto vendido.</summary>
    [HttpPost("{proyectoId:guid}/calcular")]
    [Authorize(Roles = Equipo)]
    [ProducesResponseType<LiquidacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LiquidacionDto>> Calcular(Guid proyectoId, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerEnEstadoAsync(proyectoId, User, "calcular la liquidación", ct, EstadoProyecto.Vendido);
        return await CrearDtoAsync(await gestor.CrearAsync(proyecto, User.ObtenerCorreo(), ct), proyecto, null, ct);
    }

    /// <summary>Devuelve las cuentas al productor con el motivo. Si ya había un cálculo, queda reemplazado.</summary>
    [HttpPost("{proyectoId:guid}/devolver")]
    [Authorize(Roles = Equipo)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Respuesta>> Devolver(Guid proyectoId, TextoRequest req, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerVisibleAsync(proyectoId, User, ct);
        await gestor.DevolverAsync(await gestor.ObtenerVigenteAsync(proyectoId, ct), proyecto, req.Texto.Trim(), User.ObtenerCorreo(), ct);
        return new Respuesta("Las cuentas volvieron al productor.");
    }

    /// <summary>RNF-01: envía al analista el código para aprobar.</summary>
    [HttpPost("{proyectoId:guid}/aprobar/codigo")]
    [Authorize(Roles = Equipo)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Respuesta>> EnviarCodigoAprobacion(Guid proyectoId, CancellationToken ct)
    {
        await ObtenerVigenteAsync(proyectoId, ct);
        return await EnviarCodigoAsync(PropositoOtp.AprobarLiquidacion, ct);
    }

    /// <summary>RF-24: aprueba la liquidación con el código y avisa a los inversionistas. Sin aprobación no se paga.</summary>
    [HttpPost("{proyectoId:guid}/aprobar")]
    [Authorize(Roles = Equipo)]
    [ProducesResponseType<LiquidacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LiquidacionDto>> Aprobar(Guid proyectoId, CodigoRequest req, CancellationToken ct)
    {
        var (liquidacion, proyecto) = await ObtenerVigenteAsync(proyectoId, ct);
        if (liquidacion.Estado != EstadoLiquidacion.Calculada) throw new ReglaNegocioException("Solo se aprueba una liquidación calculada.");
        if (await ValidarCodigoAsync(PropositoOtp.AprobarLiquidacion, req.Codigo, ct) is { } error) return BadRequest(error);
        await gestor.AprobarAsync(liquidacion, proyecto, User.ObtenerCorreo(), ct);
        return await CrearDtoAsync(liquidacion, proyecto, null, ct);
    }

    /// <summary>RF-24: responde un reclamo. Procedente: las cuentas vuelven al productor y habrá otra versión.</summary>
    [HttpPost("pagos/{pagoId:guid}/reclamo/respuesta")]
    [Authorize(Roles = Equipo)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Respuesta>> ResponderReclamo(Guid pagoId, ResolucionRequest req, CancellationToken ct)
    {
        var (liquidacion, pago, proyecto) = await BuscarPagoAsync(pagoId, ct);
        await gestor.ResponderReclamoAsync(liquidacion, pago, proyecto, req.Aceptar, req.Texto.Trim(), User.ObtenerCorreo(), ct);
        return new Respuesta(req.Aceptar ? "Reclamo procedente: las cuentas volvieron al productor." : "Reclamo respondido: la liquidación sigue su curso.");
    }

    // ---- Inversionista ----

    /// <summary>Mis liquidaciones: cada una con el cálculo completo y solo mi pago.</summary>
    [HttpGet("mias")]
    [Authorize(Roles = Cobradores)]
    [ProducesResponseType<IReadOnlyList<LiquidacionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LiquidacionDto>>> ListarPropias(CancellationToken ct)
    {
        var yo = User.ObtenerIdUsuario();
        // Mientras está «Calculada» el analista todavía no la aprobó: no se muestra.
        var liquidaciones = await db.Liquidaciones
            .Where(l => l.Estado != EstadoLiquidacion.Calculada && l.FechaAprobacion != null
                && l.Pagos.Any(p => db.Inversiones.Any(i => i.Id == p.InversionId && i.InversionistaId == yo)))
            .OrderByDescending(l => l.FechaCalculo).ToListAsync(ct);
        var lista = new List<LiquidacionDto>();
        foreach (var l in liquidaciones) lista.Add(await CrearDtoAsync(l, (await db.Proyectos.FindAsync([l.ProyectoId], ct))!, yo, ct));
        return lista;
    }

    /// <summary>RNF-01: envía al inversionista el código para cobrar.</summary>
    [HttpPost("pagos/{pagoId:guid}/codigo")]
    [Authorize(Roles = Cobradores)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Respuesta>> EnviarCodigoCobro(Guid pagoId, CancellationToken ct)
    {
        await BuscarPagoPropioAsync(pagoId, ct);
        return await EnviarCodigoAsync(PropositoOtp.CobrarLiquidacion, ct);
    }

    /// <summary>RF-24 y RF-25: conformidad con OTP y cuenta. También corrige la cuenta si la transferencia falló.</summary>
    [HttpPost("pagos/{pagoId:guid}/conformidad")]
    [Authorize(Roles = Cobradores)]
    [ProducesResponseType<PagoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagoDto>> DarConformidad(Guid pagoId, ConformidadRequest req, CancellationToken ct)
    {
        var (liquidacion, pago, proyecto) = await BuscarPagoPropioAsync(pagoId, ct);
        if (await ValidarCodigoAsync(PropositoOtp.CobrarLiquidacion, req.Codigo, ct) is { } error) return BadRequest(error);
        await gestor.DarConformidadAsync(liquidacion, pago, proyecto, req.Banco.Trim(), req.NumeroCuenta, ct);
        return CrearPagoDto(pago, "");
    }

    /// <summary>RF-24: reclama dentro del plazo, con su motivo.</summary>
    [HttpPost("pagos/{pagoId:guid}/reclamo")]
    [Authorize(Roles = Cobradores)]
    [ProducesResponseType<PagoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagoDto>> Reclamar(Guid pagoId, TextoRequest req, CancellationToken ct)
    {
        var (liquidacion, pago, _) = await BuscarPagoPropioAsync(pagoId, ct);
        await gestor.ReclamarAsync(liquidacion, pago, req.Texto.Trim(), ct);
        return CrearPagoDto(pago, "");
    }

    // ---- Comunes ----

    private async Task<(Liquidacion, ProyectoGanadero)> ObtenerVigenteAsync(Guid proyectoId, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerVisibleAsync(proyectoId, User, ct);
        return (await gestor.ObtenerVigenteAsync(proyectoId, ct) ?? throw new NoEncontradoException("Este proyecto todavía no tiene una liquidación."), proyecto);
    }

    private async Task<(Liquidacion, PagoLiquidacion, ProyectoGanadero)> BuscarPagoAsync(Guid pagoId, CancellationToken ct)
    {
        var liquidacion = await db.Liquidaciones.FirstOrDefaultAsync(l => l.Pagos.Any(p => p.Id == pagoId), ct)
            ?? throw new NoEncontradoException("No encontramos ese pago.");
        return (liquidacion, liquidacion.Pagos.First(p => p.Id == pagoId), (await db.Proyectos.FindAsync([liquidacion.ProyectoId], ct))!);
    }

    private async Task<(Liquidacion, PagoLiquidacion, ProyectoGanadero)> BuscarPagoPropioAsync(Guid pagoId, CancellationToken ct)
    {
        var encontrado = await BuscarPagoAsync(pagoId, ct);
        var inversion = await db.Inversiones.FindAsync([encontrado.Item2.InversionId], ct);
        return inversion!.InversionistaId == User.ObtenerIdUsuario() ? encontrado : throw new NoEncontradoException("No encontramos ese pago.");
    }

    private async Task<Respuesta> EnviarCodigoAsync(PropositoOtp proposito, CancellationToken ct)
    {
        var usuario = await usuarios.FindByIdAsync(User.ObtenerIdUsuario().ToString());
        await otp.GenerarYEnviarAsync(usuario!, proposito, ct);
        return new Respuesta("Te enviamos un código a tu correo.");
    }

    private async Task<Respuesta?> ValidarCodigoAsync(PropositoOtp proposito, string codigo, CancellationToken ct)
    {
        var resultado = await otp.ValidarAsync(User.ObtenerIdUsuario(), proposito, codigo, ct);
        return resultado == ResultadoOtp.Valido ? null : new Respuesta(OtpService.ObtenerMensaje(resultado));
    }

    /// <param name="soloDe">Inversionista que consulta: recibe únicamente sus pagos. Null = todos (equipo interno).</param>
    private async Task<LiquidacionDto> CrearDtoAsync(Liquidacion l, ProyectoGanadero p, Guid? soloDe, CancellationToken ct)
    {
        var ids = l.Pagos.Select(x => x.InversionId).ToList();
        var duenos = await (from i in db.Inversiones
                            join u in db.Users on i.InversionistaId equals u.Id
                            where ids.Contains(i.Id)
                            select new { i.Id, i.InversionistaId, u.NombreCompleto }).ToDictionaryAsync(x => x.Id, ct);
        var pagos = l.Pagos.Where(x => soloDe is null || duenos[x.InversionId].InversionistaId == soloDe)
            .OrderByDescending(x => x.CapitalBs).Select(x => CrearPagoDto(x, duenos[x.InversionId].NombreCompleto)).ToList();
        // El detalle por concepto se arma con los registros de hoy; en una versión reemplazada ya no correspondería.
        var calculo = l.Estado == EstadoLiquidacion.Reemplazada ? null : CrearCalculoDto(p, await gestor.CalcularAsync(p, ct));
        return new LiquidacionDto(l.Id, l.ProyectoId, p.Nombre, l.Version, l.Estado, l.CapitalAportadoBs, l.IngresosBs, l.CostosBs, l.PerdidasBs, l.ComisionBs,
            l.UtilidadNetaBs, l.ParteProductorBs, l.TotalInversionistasBs, l.FechaCalculo, l.FechaAprobacion, l.FechaLimiteReclamo, l.FechaFirme, l.FechaPago, calculo, pagos);
    }

    private static PagoDto CrearPagoDto(PagoLiquidacion p, string inversionista) => new(p.Id, p.InversionId, inversionista, p.CapitalBs, p.UtilidadBs, p.MontoBs,
        p.Estado, p.Banco, p.NumeroCuenta, p.MotivoFallo, p.CodigoConstancia, p.FechaPago,
        p.Reclamos.Select(r => new ReclamoLiquidacionDto(r.Id, r.Motivo, r.FechaReclamo, r.Estado, r.Respuesta, r.FechaRespuesta)).ToList());

    private static CalculoDto CrearCalculoDto(ProyectoGanadero p, CalculoLiquidacion c) => new(c.Detalle().ToList(), c.Ingresos.TotalBs, c.Costos.TotalBs,
        c.Perdidas.TotalBs, c.UtilidadBrutaBs, p.ComisionPct ?? 0, c.ComisionBs, c.UtilidadNetaBs, p.ParticipacionProductorPct, c.Reparto.ProductorBs, c.Reparto.InversionistasBs);
}
