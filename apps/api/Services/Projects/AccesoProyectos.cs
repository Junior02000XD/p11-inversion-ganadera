using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Investments;
using P11.Api.Models.Projects;
using P11.Api.Services.Auth;

namespace P11.Api.Services.Projects;

/// <summary>Quién puede ver o manejar un proyecto: la regla está en un solo lugar y la usan todos los controladores.</summary>
public class AccesoProyectos(AppDbContext db)
{
    public const string NoEncontrado = "No encontramos el proyecto.";

    /// <summary>Analista y administrador: todos. Productor: los suyos. Inversionista: donde pagó.</summary>
    public IQueryable<ProyectoGanadero> ConsultarVisibles(ClaimsPrincipal usuario)
    {
        if (EsInterno(usuario)) return db.Proyectos;
        var id = usuario.ObtenerIdUsuario();
        if (usuario.IsInRole(Roles.Productor)) return db.Proyectos.Where(p => p.ProductorId == id);
        return db.Proyectos.Where(p => db.Inversiones.Any(i => i.ProyectoId == p.Id && i.InversionistaId == id
            && (i.Estado == EstadoInversion.Pagada || i.Estado == EstadoInversion.Devuelta || i.Estado == EstadoInversion.Liquidada)));
    }

    public async Task<ProyectoGanadero> ObtenerVisibleAsync(Guid id, ClaimsPrincipal usuario, CancellationToken ct) =>
        await ConsultarVisibles(usuario).FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NoEncontradoException(NoEncontrado);

    public async Task<ProyectoGanadero> ObtenerEnEstadoAsync(Guid id, ClaimsPrincipal usuario, string accion, CancellationToken ct, params EstadoProyecto[] estados)
    {
        var proyecto = await ObtenerVisibleAsync(id, usuario, ct);
        if (!estados.Contains(proyecto.Estado))
            throw new ReglaNegocioException($"No se puede {accion}: el proyecto está {proyecto.EstadoActual.Nombre}.");
        return proyecto;
    }

    public static bool EsInterno(ClaimsPrincipal usuario) => usuario.IsInRole(Roles.Analista) || usuario.IsInRole(Roles.Administrador);
}
