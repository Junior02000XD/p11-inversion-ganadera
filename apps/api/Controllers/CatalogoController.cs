using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Dtos;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Projects;
using P11.Api.Models.Simulation;
using P11.Api.Services.Investments;
using P11.Api.Services.Simulation;

namespace P11.Api.Controllers;

/// <summary>
/// CU «Explorar catálogo y simular escenarios»: RF-11 (catálogo con filtros) y RF-12 (simulador).
/// Solo muestra proyectos publicados («En financiamiento»).
/// </summary>
[ApiController]
[Route("api/catalogo")]
[Authorize(Roles = $"{Roles.Inversionista},{Roles.Administrador}")]
[Produces("application/json")]
public class CatalogoController(AppDbContext db, GestorInversiones inversiones) : ControllerBase
{
    /// <summary>RF-11: proyectos publicados. Cada filtro es opcional; los que se envían se combinan.</summary>
    /// <param name="linea">Engorde o Lecheria.</param>
    /// <param name="plazoMaximo">Plazo del proyecto, en meses, como máximo.</param>
    /// <param name="minimoHasta">Solo proyectos cuya inversión mínima es menor o igual a este monto (Bs).</param>
    /// <param name="zona">Texto que debe aparecer en la ubicación (por ejemplo «Warnes»).</param>
    /// <param name="riesgo">Bajo, Medio o Alto.</param>
    /// <param name="ct">Cancelación de la petición.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProyectoCatalogoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProyectoCatalogoDto>>> Listar(
        [FromQuery] LineaProductiva? linea, [FromQuery] int? plazoMaximo, [FromQuery] decimal? minimoHasta,
        [FromQuery] string? zona, [FromQuery] NivelRiesgo? riesgo, CancellationToken ct)
    {
        var consulta = ConsultarProyectosPublicados();
        if (linea == LineaProductiva.Engorde) consulta = consulta.Where(p => p is ProyectoEngorde);
        if (linea == LineaProductiva.Lecheria) consulta = consulta.Where(p => p is ProyectoLecheria);
        if (plazoMaximo is { } plazo) consulta = consulta.Where(p => p.PlazoMeses <= plazo);
        if (minimoHasta is { } tope) consulta = consulta.Where(p => p.InversionMinimaBs <= tope);
        if (riesgo is { } nivel) consulta = consulta.Where(p => p.NivelRiesgo == nivel);
        if (!string.IsNullOrWhiteSpace(zona))
        {
            var texto = zona.Trim().ToLower();
            consulta = consulta.Where(p => p.Ubicacion.ToLower().Contains(texto));
        }

        var proyectos = await consulta.OrderBy(p => p.Ronda!.FechaCierrePrevista).ToListAsync(ct);
        var cupos = await inversiones.CuposAsync(proyectos.Select(p => (p.Id, p.MontoRequeridoBs)).ToList(), ct);
        return proyectos.Select(p => ProyectoCatalogoDto.CrearDesde(p, cupos[p.Id], inversiones.MinutosReserva)).ToList();
    }

    /// <summary>Un proyecto del catálogo, con sus riesgos y supuestos.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProyectoCatalogoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProyectoCatalogoDto>> Obtener(Guid id, CancellationToken ct)
    {
        var proyecto = await ConsultarProyectosPublicados().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (proyecto is null) return NotFound(new Respuesta("Ese proyecto no está en el catálogo."));
        return ProyectoCatalogoDto.CrearDesde(proyecto, await inversiones.CupoAsync(proyecto.Id, proyecto.MontoRequeridoBs, ct), inversiones.MinutosReserva);
    }

    /// <summary>RF-12: tres escenarios para el monto indicado, con los supuestos del analista o los que elija el inversionista.</summary>
    [HttpPost("{id:guid}/simulacion")]
    [ProducesResponseType<SimulacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SimulacionDto>> Simular(Guid id, SimulacionRequest req, CancellationToken ct)
    {
        var proyecto = await ConsultarProyectosPublicados().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (proyecto is null) return NotFound(new Respuesta("Ese proyecto no está en el catálogo."));

        var supuestos = new SupuestosSimulacion(req.RendimientoPct, req.CostosPct, req.MortalidadPct, req.VariacionPct);
        var escenarios = SimuladorEscenarios.Simular(proyecto, req.MontoBs, supuestos)
            .Select(e => new EscenarioDto(e.Tipo, e.RendimientoPct, e.CostosPct, e.MortalidadPct, e.ValorEstimadoBs, e.ResultadoBs(req.MontoBs), e.ComisionBs, e.ParteProductorBs))
            .ToList();
        var propios = SimuladorEscenarios.UsaSupuestosPropios(proyecto, supuestos);
        var advertencia = propios
            ? ConfiguracionEscenario.Advertencia + " Calculado con supuestos elegidos por ti, no con los del analista."
            : ConfiguracionEscenario.Advertencia;
        return new SimulacionDto(proyecto.Id, req.MontoBs, proyecto.InversionMinimaBs, escenarios, propios, advertencia, proyecto.Riesgos);
    }

    private IQueryable<ProyectoGanadero> ConsultarProyectosPublicados() => db.Proyectos.Where(p => p.Estado == EstadoProyecto.EnFinanciamiento);
}
