using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Investments;
using P11.Api.Models.Projects;
using P11.Api.Services.Auth;
using P11.Api.Services.Projects;
using P11.Api.Services.Rounds;

namespace P11.Api.Controllers;

/// <summary>CU «Cerrar ronda de financiamiento» (RF-17). El cierre lo hace el sistema; acá se consulta y, con el mínimo ya pagado, se adelanta.</summary>
[ApiController]
[Route("api/rondas")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class RondasController(AppDbContext db, AccesoProyectos acceso, GestorRondas gestor) : ControllerBase
{
    /// <summary>Las rondas de los proyectos que puede ver quien consulta, de la más nueva a la más vieja.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RondaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RondaDto>>> Listar(CancellationToken ct)
    {
        var proyectos = await acceso.ConsultarVisibles(User).Where(p => p.Ronda != null).ToListAsync(ct);
        var rondas = new List<RondaDto>();
        foreach (var p in proyectos.OrderByDescending(p => p.Ronda!.FechaApertura)) rondas.Add(await CrearDtoAsync(p, ct));
        return rondas;
    }

    /// <summary>La ronda de un proyecto.</summary>
    [HttpGet("{proyectoId:guid}")]
    [ProducesResponseType<RondaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RondaDto>> Obtener(Guid proyectoId, CancellationToken ct)
    {
        var proyecto = await acceso.ObtenerVisibleAsync(proyectoId, User, ct);
        return proyecto.Ronda is null ? NotFound(new Respuesta("Este proyecto todavía no abrió su ronda.")) : await CrearDtoAsync(proyecto, ct);
    }

    /// <summary>Adelanta el cierre. Solo si el financiamiento mínimo ya está pagado (409 si no).</summary>
    [HttpPost("{proyectoId:guid}/cerrar")]
    [Authorize(Roles = $"{Roles.Analista},{Roles.Administrador}")]
    [ProducesResponseType<RondaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RondaDto>> AdelantarCierre(Guid proyectoId, CancellationToken ct)
    {
        await gestor.AdelantarCierreAsync(proyectoId, User.ObtenerCorreo(), ct);
        return await Obtener(proyectoId, ct);
    }

    private async Task<RondaDto> CrearDtoAsync(ProyectoGanadero p, CancellationToken ct)
    {
        var yo = User.ObtenerIdUsuario();
        var pagadas = await db.Inversiones.Where(i => i.ProyectoId == p.Id
            && (i.Estado == EstadoInversion.Pagada || i.Estado == EstadoInversion.Devuelta || i.Estado == EstadoInversion.Liquidada)).ToListAsync(ct);
        var mias = pagadas.Where(i => i.InversionistaId == yo).ToList();
        var r = p.Ronda!;
        return new RondaDto(p.Id, p.Nombre, p.Linea, r.Estado, p.Estado, p.MontoRequeridoBs, p.FinanciamientoMinimoBs,
            r.MontoRecaudadoBs ?? pagadas.Sum(i => i.MontoBs), pagadas.Select(i => i.InversionistaId).Distinct().Count(),
            r.FechaApertura, r.FechaCierrePrevista, r.FechaCierreReal,
            mias.Count == 0 ? null : mias.Sum(i => i.MontoBs), mias.Count == 0 ? null : mias.Sum(i => i.ParticipacionPct));
    }
}
