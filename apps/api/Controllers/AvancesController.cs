using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Operations;
using P11.Api.Services;
using P11.Api.Services.Auth;
using P11.Api.Services.Files;
using P11.Api.Services.Operations;
using P11.Api.Services.Projects;

namespace P11.Api.Controllers;

/// <summary>CU «Registrar avance productivo» (RF-18, RF-19): el productor registra y el analista revisa los observados.</summary>
[ApiController]
[Route("api/avances")]
[Authorize(Roles = $"{Roles.Productor},{Roles.Analista},{Roles.Administrador}")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class AvancesController(
    AppDbContext db, AccesoProyectos acceso, RegistroEvidencias evidencias, ControlGanado control,
    IOptions<ReglasNegocioOptions> reglas, TimeProvider reloj) : ControllerBase
{
    /// <summary>Proyectos en ejecución sobre los que se puede registrar (el celular los guarda para trabajar sin señal).</summary>
    [HttpGet("proyectos")]
    [ProducesResponseType<IReadOnlyList<ProyectoResumenDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProyectoResumenDto>>> ListarProyectos(CancellationToken ct) =>
        (await acceso.ConsultarVisibles(User).Where(p => p.Estado == EstadoProyecto.EnEjecucion).OrderBy(p => p.Nombre).ToListAsync(ct))
            .Select(ProyectoResumenDto.CrearDesde).ToList();

    /// <summary>Avances de un proyecto, del más nuevo al más viejo.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AvanceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AvanceDto>>> Listar([FromQuery] Guid? proyectoId, [FromQuery] EstadoAvance? estado, CancellationToken ct)
    {
        var visibles = acceso.ConsultarVisibles(User).Select(p => p.Id);
        var consulta = db.Avances.Where(a => visibles.Contains(a.ProyectoId));
        if (proyectoId is { } id) consulta = consulta.Where(a => a.ProyectoId == id);
        if (estado is { } e) consulta = consulta.Where(a => a.Estado == e);
        return (await consulta.OrderByDescending(a => a.FechaMedicion).ToListAsync(ct)).Select(AvanceDto.CrearDesde).ToList();
    }

    /// <summary>
    /// RF-18: guarda el avance con foto, fecha y ubicación. Si está fuera de rango queda observado (RF-19).
    /// Si ese id ya existe responde 200 con el que está guardado: reenviar no duplica (RNF-04).
    /// </summary>
    [HttpPost("{proyectoId:guid}")]
    [Authorize(Roles = $"{Roles.Productor},{Roles.Administrador}")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType<AvanceDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<AvanceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvanceDto>> Registrar(Guid proyectoId, [FromForm] AvanceRequest req, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerVisibleAsync(proyectoId, User, ct);
        var existente = await db.Avances.FirstOrDefaultAsync(a => a.Id == req.Id && a.ProyectoId == proyectoId, ct);
        if (existente is not null) return Ok(AvanceDto.CrearDesde(existente));
        if (proyecto.Estado != EstadoProyecto.EnEjecucion)
            throw new ReglaNegocioException($"No se puede registrar un avance: el proyecto está {proyecto.EstadoActual.Nombre}.");

        if (req.FechaMedicion > reloj.GetUtcNow().AddMinutes(10)) throw new DatoInvalidoException(nameof(req.FechaMedicion), "La medición no puede ser futura.");
        if (proyecto.Linea == LineaProductiva.Engorde && req.PesoPromedioKg is null) throw new DatoInvalidoException(nameof(req.PesoPromedioKg), "Indica el peso promedio.");
        if (proyecto.Linea == LineaProductiva.Lecheria && req.LitrosPorDia is null) throw new DatoInvalidoException(nameof(req.LitrosPorDia), "Indica los litros por día.");

        var foto = await evidencias.GuardarAsync(req.Foto, nameof(req.Foto), TipoDocumento.FotoAvance, proyectoId, User.ObtenerIdUsuario(), ct);
        var avance = new AvanceProductivo
        {
            Id = req.Id!.Value, ProyectoId = proyectoId, FechaMedicion = req.FechaMedicion!.Value, FechaRegistro = reloj.GetUtcNow(),
            CabezasVivas = req.CabezasVivas,
            PesoPromedioKg = proyecto.Linea == LineaProductiva.Engorde ? req.PesoPromedioKg : null,
            LitrosPorDia = proyecto.Linea == LineaProductiva.Lecheria ? req.LitrosPorDia : null,
            Latitud = req.Latitud!.Value, Longitud = req.Longitud!.Value, FotoId = foto.Id, Observaciones = req.Observaciones?.Trim(),
            CorreoRegistrador = User.ObtenerCorreo(),
        };

        // RF-19: se compara con el último avance que no fue observado ni descartado.
        var anterior = await db.Avances
            .Where(a => a.ProyectoId == proyectoId && (a.Estado == EstadoAvance.Aceptado || a.Estado == EstadoAvance.Validado))
            .OrderByDescending(a => a.FechaMedicion).FirstOrDefaultAsync(ct);
        var existencias = await control.CalcularAsync(proyectoId, ct, HoraLocal.ObtenerDia(avance.FechaMedicion));
        if (ReglaAvance.CrearCadena().Revisar(new ContextoAvance(avance, anterior, existencias.Vivas, reglas.Value)) is { } motivo)
            avance.MarcarObservado(motivo);

        db.Avances.Add(avance);
        await db.SaveChangesAsync(ct);
        return Created($"/api/avances?proyectoId={proyectoId}", AvanceDto.CrearDesde(avance));
    }

    /// <summary>RF-19: el analista valida o descarta un avance observado, con su comentario.</summary>
    [HttpPost("{id:guid}/revision")]
    [Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
    [ProducesResponseType<AvanceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvanceDto>> Revisar(Guid id, ResolucionRequest req, CancellationToken ct)
    {
        var avance = await db.Avances.FindAsync([id], ct) ?? throw new NoEncontradoException("No encontramos el avance.");
        avance.Revisar(req.Aceptar, req.Texto.Trim(), User.ObtenerCorreo(), reloj.GetUtcNow());
        await db.SaveChangesAsync(ct);
        return AvanceDto.CrearDesde(avance);
    }
}
