using P11.Api.Models.Settlements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P11.Api.Dtos;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Investments;
using P11.Api.Services.Auth;

namespace P11.Api.Controllers;

/// <summary>
/// CU «Consultar portafolio»: las participaciones pagadas del inversionista y su constancia (RF-16).
/// RF-26: muestra activas y cerradas, con el estado del proyecto, el monto y el resultado cobrado.
/// </summary>
[ApiController]
[Route("api/portafolio")]
[Authorize(Roles = $"{Roles.Inversionista},{Roles.Administrador}")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public class PortafolioController(AppDbContext db) : ControllerBase
{
    /// <summary>Mis participaciones (las que se pagaron alguna vez), con su resultado y los totales.</summary>
    [HttpGet]
    [ProducesResponseType<PortafolioDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PortafolioDto>> Obtener(CancellationToken ct)
    {
        var yo = User.ObtenerIdUsuario();
        var filas = await (
            from i in db.Inversiones
            join p in db.Proyectos on i.ProyectoId equals p.Id
            where i.InversionistaId == yo && i.FechaPago != null
            orderby i.FechaPago descending
            select new { Inversion = i, Proyecto = p })
            .ToListAsync(ct);
        var ids = filas.Select(f => f.Inversion.Id).ToList();
        var cobros = await db.PagosLiquidacion.Where(p => ids.Contains(p.InversionId) && p.Estado == EstadoPagoLiquidacion.Pagado)
            .ToDictionaryAsync(p => p.InversionId, ct);

        var participaciones = filas.Select(f =>
        {
            var cobro = cobros.GetValueOrDefault(f.Inversion.Id);
            var devuelto = f.Inversion.Estado == EstadoInversion.Devuelta ? f.Inversion.MontoBs : (decimal?)null;
            return new ParticipacionDto(InversionDto.CrearDesde(f.Inversion, f.Proyecto), f.Proyecto.Estado,
                cobro?.MontoBs ?? devuelto, cobro?.UtilidadBs ?? (devuelto is null ? null : 0m), cobro?.CodigoConstancia);
        }).ToList();
        var activas = participaciones.Where(p => p.Inversion.Estado == EstadoInversion.Pagada).ToList();
        return new PortafolioDto(activas.Sum(p => p.Inversion.MontoBs), participaciones.Sum(p => p.CobradoBs ?? 0),
            participaciones.Sum(p => p.ResultadoBs ?? 0), participaciones);
    }

    /// <summary>RF-16: la constancia de una participación pagada; 404 si no es mía o todavía no está pagada.</summary>
    [HttpGet("{inversionId:guid}/constancia")]
    [ProducesResponseType<ConstanciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<Respuesta>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConstanciaDto>> ObtenerConstancia(Guid inversionId, CancellationToken ct)
    {
        var yo = User.ObtenerIdUsuario();
        var inversion = await db.Inversiones.FirstOrDefaultAsync(
            i => i.Id == inversionId && i.InversionistaId == yo && i.FechaPago != null, ct);
        if (inversion is null) return NotFound(new Respuesta("No hay una constancia para esa inversión."));

        var proyecto = await db.Proyectos.FindAsync([inversion.ProyectoId], ct);
        var usuario = await db.Users.FindAsync([yo], ct);
        return new ConstanciaDto(inversion.CodigoConstancia!, usuario!.NombreCompleto, usuario.Ci,
            InversionDto.CrearDesde(inversion, proyecto!), proyecto!.Ubicacion, proyecto.PlazoMeses);
    }
}
