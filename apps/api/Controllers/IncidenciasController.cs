using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Finance;
using P11.Api.Models.Operations;
using P11.Api.Services;
using P11.Api.Services.Auth;
using P11.Api.Services.Files;
using P11.Api.Services.Finance;
using P11.Api.Services.Notifications;
using P11.Api.Services.Operations;
using P11.Api.Services.Projects;

namespace P11.Api.Controllers;

/// <summary>CU «Gestionar incidencias» (RF-20) y su extensión «Gestionar reclamo al seguro» (RF-21).</summary>
[ApiController]
[Route("api/incidencias")]
[Authorize(Roles = $"{Roles.Productor},{Roles.Analista},{Roles.Administrador}")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class IncidenciasController(
    AppDbContext db, AccesoProyectos acceso, RegistroEvidencias evidencias, LibroDinero libro, ControlGanado control,
    Notificador notificador, TimeProvider reloj) : ControllerBase
{
    /// <summary>Incidencias de los proyectos que puede ver quien consulta, de la más nueva a la más vieja.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<IncidenciaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IncidenciaDto>>> Listar([FromQuery] bool soloConReclamo, CancellationToken ct)
    {
        var filas = await (from i in db.Incidencias
                           join p in acceso.ConsultarVisibles(User) on i.ProyectoId equals p.Id
                           orderby i.FechaReporte descending
                           select new { Incidencia = i, p.Nombre }).ToListAsync(ct);
        return filas.Where(f => !soloConReclamo || f.Incidencia.Reclamo is not null || f.Incidencia.Estado == EstadoIncidencia.Validada)
            .Select(f => IncidenciaDto.CrearDesde(f.Incidencia, f.Nombre)).ToList();
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> Obtener(Guid id, CancellationToken ct)
    {
        var (incidencia, proyecto) = await BuscarAsync(id, ct);
        return IncidenciaDto.CrearDesde(incidencia, proyecto);
    }

    /// <summary>RF-20: reporta con evidencia y avisa a los inversionistas.</summary>
    [HttpPost("{proyectoId:guid}")]
    [Authorize(Roles = $"{Roles.Productor},{Roles.Administrador}")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> Reportar(Guid proyectoId, [FromForm] IncidenciaRequest req, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerEnEstadoAsync(proyectoId, User, "reportar una incidencia", ct, EstadoProyecto.EnEjecucion);
        var hoy = HoraLocal.ObtenerDia(reloj.GetUtcNow());
        if (req.FechaOcurrencia > hoy) throw new DatoInvalidoException(nameof(req.FechaOcurrencia), "La fecha no puede ser futura.");
        var vivas = (await control.CalcularAsync(proyectoId, ct)).Vivas;
        if (req.CabezasAfectadas > vivas) throw new DatoInvalidoException(nameof(req.CabezasAfectadas), $"En el predio hay {vivas} cabezas.");
        if (req.Tipo is TipoIncidencia.Mortalidad or TipoIncidencia.Robo && req.CabezasAfectadas == 0)
            throw new DatoInvalidoException(nameof(req.CabezasAfectadas), "Indica cuántas cabezas se perdieron.");

        var evidencia = await evidencias.GuardarAsync(req.Evidencia, nameof(req.Evidencia), TipoDocumento.EvidenciaIncidencia, proyectoId, User.ObtenerIdUsuario(), ct);
        var incidencia = new Incidencia
        {
            ProyectoId = proyectoId, Tipo = req.Tipo!.Value, FechaOcurrencia = req.FechaOcurrencia!.Value, FechaReporte = reloj.GetUtcNow(),
            CabezasAfectadas = req.CabezasAfectadas, Descripcion = req.Descripcion.Trim(), GastoExtraordinarioBs = req.GastoExtraordinarioBs,
            EvidenciaId = evidencia.Id, CorreoRegistrador = User.ObtenerCorreo(),
        };
        db.Incidencias.Add(incidencia);
        await db.SaveChangesAsync(ct);
        await notificador.AvisarInversionistasAsync(proyectoId,
            (canal, _) => new AvisoIncidencia(canal, proyecto.Nombre, incidencia.Tipo.ToString(), incidencia.CabezasAfectadas, incidencia.Descripcion), ct);
        return Created($"/api/incidencias/{incidencia.Id}", IncidenciaDto.CrearDesde(incidencia, proyecto.Nombre));
    }

    /// <summary>El analista pide el certificado veterinario u otro informe.</summary>
    [HttpPost("{id:guid}/solicitar-informe")]
    [Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> SolicitarInforme(Guid id, TextoRequest req, CancellationToken ct)
    {
        var (incidencia, proyecto) = await BuscarAsync(id, ct);
        incidencia.SolicitarInforme(req.Texto.Trim(), User.ObtenerCorreo());
        await db.SaveChangesAsync(ct);
        var ficha = await db.Proyectos.FindAsync([incidencia.ProyectoId], ct);
        await notificador.AvisarProductorAsync(ficha!, canal => new AvisoNovedad(canal, proyecto, "el analista pide un informe", req.Texto.Trim()), ct);
        return IncidenciaDto.CrearDesde(incidencia, proyecto);
    }

    /// <summary>El productor adjunta el certificado veterinario.</summary>
    [HttpPost("{id:guid}/certificado")]
    [Authorize(Roles = $"{Roles.Productor},{Roles.Administrador}")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> AdjuntarCertificado(Guid id, IFormFile? archivo, CancellationToken ct)
    {
        var (incidencia, proyecto) = await BuscarAsync(id, ct);
        if (!incidencia.EstaAbierta) throw new ReglaNegocioException("Esta incidencia ya está cerrada.");
        var certificado = await evidencias.GuardarAsync(archivo, "Archivo", TipoDocumento.CertificadoVeterinario, incidencia.ProyectoId, User.ObtenerIdUsuario(), ct);
        incidencia.AdjuntarCertificado(certificado.Id);
        await db.SaveChangesAsync(ct);
        return IncidenciaDto.CrearDesde(incidencia, proyecto);
    }

    /// <summary>El analista valida o descarta. Al validar, el gasto extraordinario sale del saldo del proyecto.</summary>
    [HttpPost("{id:guid}/resolucion")]
    [Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> Resolver(Guid id, ResolucionRequest req, CancellationToken ct)
    {
        var (incidencia, proyecto) = await BuscarAsync(id, ct);
        incidencia.Resolver(req.Aceptar, req.Texto.Trim(), User.ObtenerCorreo(), reloj.GetUtcNow());
        if (req.Aceptar && incidencia.GastoExtraordinarioBs > 0)
        {
            await libro.ValidarSaldoAsync(incidencia.ProyectoId, incidencia.GastoExtraordinarioBs, ct);
            libro.Registrar(incidencia.ProyectoId, TipoMovimiento.GastoIncidencia, incidencia.GastoExtraordinarioBs, $"Gasto por {incidencia.Tipo.ToString().ToLowerInvariant()}");
        }
        await db.SaveChangesAsync(ct);
        return IncidenciaDto.CrearDesde(incidencia, proyecto);
    }

    /// <summary>RF-21: presenta el reclamo a la aseguradora (solo de una incidencia validada).</summary>
    [HttpPost("{id:guid}/reclamo")]
    [Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> PresentarReclamo(Guid id, ReclamoSeguroRequest req, CancellationToken ct)
    {
        var (incidencia, proyecto) = await BuscarAsync(id, ct);
        await acceso.ObtenerEnEstadoAsync(incidencia.ProyectoId, User, "reclamar al seguro", ct, EstadoProyecto.EnEjecucion);
        incidencia.PresentarReclamo(req.Aseguradora.Trim(), req.NumeroPoliza.Trim(), req.MontoReclamadoBs, User.ObtenerCorreo(), reloj.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return IncidenciaDto.CrearDesde(incidencia, proyecto);
    }

    /// <summary>RF-21: registra la respuesta de la aseguradora. Si paga, la indemnización entra al proyecto.</summary>
    [HttpPost("{id:guid}/reclamo/respuesta")]
    [Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
    [ProducesResponseType<IncidenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IncidenciaDto>> RegistrarRespuestaSeguro(Guid id, RespuestaSeguroRequest req, CancellationToken ct)
    {
        var (incidencia, proyecto) = await BuscarAsync(id, ct);
        var reclamo = incidencia.Reclamo ?? throw new ReglaNegocioException("Esta incidencia no tiene un reclamo presentado.");
        reclamo.RegistrarRespuesta(req.Pagado, req.MontoIndemnizadoBs, req.Respuesta.Trim(), reloj.GetUtcNow());
        if (req.Pagado)
            libro.Registrar(incidencia.ProyectoId, TipoMovimiento.Indemnizacion, reclamo.MontoIndemnizadoBs!.Value, $"Indemnización de {reclamo.Aseguradora}", reclamo.NumeroPoliza);
        await db.SaveChangesAsync(ct);
        await notificador.AvisarInversionistasAsync(incidencia.ProyectoId, (canal, _) => new AvisoNovedad(canal, proyecto,
            req.Pagado ? "el seguro pagó la indemnización" : "el seguro rechazó el reclamo", req.Respuesta.Trim()), ct);
        return IncidenciaDto.CrearDesde(incidencia, proyecto);
    }

    private async Task<(Incidencia, string)> BuscarAsync(Guid id, CancellationToken ct)
    {
        var incidencia = await db.Incidencias.FirstOrDefaultAsync(i => i.Id == id, ct) ?? throw new NoEncontradoException("No encontramos la incidencia.");
        var proyecto = await acceso.ObtenerVisibleAsync(incidencia.ProyectoId, User, ct);
        return (incidencia, proyecto.Nombre);
    }
}
