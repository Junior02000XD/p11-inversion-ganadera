using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Dtos;
using P11.Api.Models;
using P11.Api.Models.Dossiers;
using P11.Api.Services.Documents;
using P11.Api.Services.Dossiers;
using P11.Api.Services.Projects;

namespace P11.Api.Controllers;

/// <summary>CU «Consultar expediente del proyecto» (RF-22): la línea de tiempo, sus documentos y el dinero (RNF-09).</summary>
[ApiController]
[Route("api/expedientes")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class ExpedientesController(AppDbContext db, AccesoProyectos acceso, ArmadorExpediente armador, IVisorDocumentos visor) : ControllerBase
{
    /// <summary>Proyectos publicados cuyo expediente puede ver quien consulta.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProyectoResumenDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProyectoResumenDto>>> Listar(CancellationToken ct) =>
        (await acceso.ConsultarVisibles(User).Where(p => p.FechaPublicacion != null).OrderByDescending(p => p.FechaPublicacion).ToListAsync(ct))
            .Select(ProyectoResumenDto.CrearDesde).ToList();

    /// <summary>El expediente completo. Se arma en el momento con los registros del proyecto: no tiene tabla propia.</summary>
    [HttpGet("{proyectoId:guid}")]
    [ProducesResponseType<VistaExpediente>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VistaExpediente>> Obtener(Guid proyectoId, CancellationToken ct) =>
        await armador.ArmarAsync(await acceso.ObtenerVisibleAsync(proyectoId, User, ct), User, ct);

    /// <summary>RNF-09: cada movimiento de dinero y el saldo. En un proyecto liquidado el saldo es cero.</summary>
    [HttpGet("{proyectoId:guid}/conciliacion")]
    [ProducesResponseType<ConciliacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConciliacionDto>> Conciliar(Guid proyectoId, CancellationToken ct)
    {
        await acceso.ObtenerVisibleAsync(proyectoId, User, ct);
        var movimientos = await db.Movimientos.Where(m => m.ProyectoId == proyectoId).OrderBy(m => m.Fecha).ToListAsync(ct);
        return new ConciliacionDto(movimientos.Where(m => m.EsEntrada).Sum(m => m.MontoBs), movimientos.Where(m => !m.EsEntrada).Sum(m => m.MontoBs),
            movimientos.Sum(m => m.MontoConSigno),
            movimientos.Select(m => new MovimientoDto(m.Fecha, m.Tipo, m.MontoBs, m.MontoConSigno, m.Descripcion, m.Referencia)).ToList());
    }

    /// <summary>Abre un documento del expediente, descifrado. El proxy revisa que quien lo pide pueda ver el proyecto.</summary>
    [HttpGet("documentos/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarDocumento(Guid id, CancellationToken ct)
    {
        var archivo = await visor.AbrirAsync(id, User, ct);
        return archivo is null ? NotFound(new Respuesta("No encontramos el documento.")) : File(archivo.Datos, archivo.ContentType, archivo.Nombre);
    }
}
