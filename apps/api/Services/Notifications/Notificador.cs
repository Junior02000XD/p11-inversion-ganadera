using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Models.Investments;
using P11.Api.Models.Projects;

namespace P11.Api.Services.Notifications;

/// <summary>Manda avisos a las personas de un proyecto. Si un correo falla se registra y se sigue: lo importante ya está guardado.</summary>
public class Notificador(AppDbContext db, ICanalAviso canal, ILogger<Notificador> log)
{
    /// <summary>A cada inversionista con dinero en el proyecto; el aviso puede depender de su inversión.</summary>
    public async Task AvisarInversionistasAsync(Guid proyectoId, Func<ICanalAviso, Inversion, Aviso> crear, CancellationToken ct)
    {
        var filas = await (
            from i in db.Inversiones
            join u in db.Users on i.InversionistaId equals u.Id
            where i.ProyectoId == proyectoId
                && (i.Estado == EstadoInversion.Pagada || i.Estado == EstadoInversion.Devuelta || i.Estado == EstadoInversion.Liquidada)
            select new { Inversion = i, u.Email }).ToListAsync(ct);
        foreach (var f in filas) await EnviarAsync(crear(canal, f.Inversion), f.Email, ct);
    }

    public async Task AvisarProductorAsync(ProyectoGanadero proyecto, Func<ICanalAviso, Aviso> crear, CancellationToken ct)
    {
        var productor = await db.Users.FindAsync([proyecto.ProductorId], ct);
        await EnviarAsync(crear(canal), productor?.Email, ct);
    }

    public async Task AvisarUsuarioAsync(Guid usuarioId, Func<ICanalAviso, Aviso> crear, CancellationToken ct)
    {
        var usuario = await db.Users.FindAsync([usuarioId], ct);
        await EnviarAsync(crear(canal), usuario?.Email, ct);
    }

    private async Task EnviarAsync(Aviso aviso, string? correo, CancellationToken ct)
    {
        if (correo is null) return;
        try { await aviso.EnviarAsync(correo, ct); }
        catch (Exception ex) { log.LogError(ex, "No se pudo enviar {Aviso} a {Correo}", aviso.GetType().Name, correo); }
    }
}
