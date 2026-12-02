using P11.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using P11.Api.Configuration;
using P11.Api.Dtos;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Projects.States;
using P11.Api.Services.Projects;
using P11.Api.Services.Auth;

namespace P11.Api.Controllers;

/// <summary>RF-09 evaluación técnica y RF-10 publicación, a cargo del analista.</summary>
[ApiController]
[Route("api/analista/proyectos")]
[Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
public class EvaluacionProyectosController(
    AppDbContext db, GestorCicloProyecto ciclo, TimeProvider reloj, IOptions<PlazosOptions> plazos,
    IOptions<ReglasNegocioOptions> reglas) : ControllerBase
{
    /// <summary>Proyectos por estado para el analista, por defecto los que esperan evaluación (RF-09).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProyectoEvaluacionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProyectoEvaluacionDto>>> Listar(
        [FromQuery] EstadoProyecto estado = EstadoProyecto.EnRevision, CancellationToken ct = default)
    {
        var filas = await (
            from p in db.Proyectos
            join u in db.Users on p.ProductorId equals u.Id
            where p.Estado == estado
            orderby p.FechaCreacion
            select new { Proyecto = p, u.NombreCompleto, u.Email })
            .ToListAsync(ct);
        return filas.Select(f => new ProyectoEvaluacionDto(ProyectoDto.CrearDesde(f.Proyecto), f.NombreCompleto, f.Email!, [], [])).ToList();
    }

    /// <summary>Un proyecto con su productor y su historial, para evaluarlo.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProyectoEvaluacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProyectoEvaluacionDto>> Obtener(Guid id, CancellationToken ct)
    {
        var proyecto = await db.Proyectos.FindAsync([id], ct);
        if (proyecto is null) return NotFound(new Respuesta("No encontramos el proyecto."));
        var productor = await db.Users.FindAsync([proyecto.ProductorId], ct);
        var historial = await db.HistorialProyectos
            .Where(h => h.ProyectoId == id)
            .OrderBy(h => h.Fecha)
            .ToListAsync(ct);
        var evaluaciones = await db.EvaluacionesTecnicas.Where(e => e.ProyectoId == id).OrderBy(e => e.FechaRegistro).ToListAsync(ct);
        return new ProyectoEvaluacionDto(ProyectoDto.CrearDesde(proyecto), productor?.NombreCompleto ?? "", productor?.Email ?? "",
            historial.Select(HistorialProyectoDto.CrearDesde).ToList(), evaluaciones.Select(EvaluacionTecnicaDto.CrearDesde).ToList());
    }

    /// <summary>
    /// La decisión del analista se convierte en un comando; el estado del proyecto decide si vale.
    /// Un proyecto que no está en revisión técnica, o una aprobación sin riesgos ni supuestos, responde 409.
    /// </summary>
    [HttpPost("{id:guid}/decision")]
    [ProducesResponseType<ProyectoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProyectoDto>> Decidir(Guid id, EvaluacionRequest req, CancellationToken ct)
    {
        var texto = req.Observaciones?.Trim() ?? "";
        if (req.Decision != DecisionProyecto.Aprobar && texto.Length == 0)
            return BadRequest(new Respuesta("Escribe las observaciones o el motivo para el productor."));

        var analista = User.ObtenerCorreo();
        ComandoProyecto? comando = req.Decision switch
        {
            DecisionProyecto.Observar => new ObservarProyecto(id, analista, texto),
            DecisionProyecto.Rechazar => new RechazarProyecto(id, analista, texto),
            DecisionProyecto.Aprobar => new AprobarYPublicarProyecto(id, analista, texto.Length > 0 ? texto : "Aprobado en evaluación técnica.",
                req.ConvertirADatosPublicacion(), reloj.GetUtcNow(), plazos.Value.DiasRonda, reglas.Value.ComisionPct),
            _ => null,
        };
        if (comando is null) return BadRequest(new Respuesta("La decisión debe ser Aprobar, Observar o Rechazar."));

        // RF-09: la visita y el checklist quedan guardados junto con la decisión.
        if (!await db.Proyectos.AnyAsync(p => p.Id == id, ct)) return NotFound(new Respuesta("No encontramos el proyecto."));
        var evaluacion = req.CrearEvaluacion(id, analista, reloj.GetUtcNow());
        if (req.Decision == DecisionProyecto.Aprobar && evaluacion.ObtenerRequisitoFaltante(HoraLocal.ObtenerDia(reloj.GetUtcNow())) is { } falta)
            return Conflict(new Respuesta(falta));
        db.EvaluacionesTecnicas.Add(evaluacion);

        try
        {
            var proyecto = await ciclo.EjecutarAsync(comando, ct);
            return proyecto is null ? NotFound(new Respuesta("No encontramos el proyecto.")) : ProyectoDto.CrearDesde(proyecto);
        }
        catch (TransicionInvalidaException ex)
        {
            return Conflict(new Respuesta(ex.Message));
        }
    }
}
