using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Finance;
using P11.Api.Models.Investments;
using P11.Api.Models.Projects;
using P11.Api.Services.Finance;
using P11.Api.Services.Investments;
using P11.Api.Services.Notifications;
using P11.Api.Services.Projects;

namespace P11.Api.Services.Rounds;

/// <summary>
/// RF-17: cierra las rondas. Una ronda cierra en su fecha, o antes si la meta ya está pagada.
/// Si llegó al mínimo, fija la participación definitiva de cada uno; si no, devuelve todos los aportes.
/// </summary>
public class GestorRondas(
    AppDbContext db, GestorCicloProyecto ciclo, GestorInversiones inversiones, LibroDinero libro, Notificador notificador, TimeProvider reloj)
{
    public const string Sistema = "sistema";

    /// <summary>Cierra la ronda si ya corresponde. Devuelve true si la cerró.</summary>
    public async Task<bool> CerrarSiCorrespondeAsync(Guid proyectoId, CancellationToken ct)
    {
        var proyecto = await db.Proyectos.FindAsync([proyectoId], ct);
        if (proyecto is not { Estado: EstadoProyecto.EnFinanciamiento, Ronda: { } ronda }) return false;

        var delProyecto = await db.Inversiones.Where(i => i.ProyectoId == proyectoId).ToListAsync(ct);
        var recaudado = delProyecto.Where(i => i.Estado == EstadoInversion.Pagada).Sum(i => i.MontoBs);
        var metaPagada = recaudado >= proyecto.MontoRequeridoBs;
        if (!metaPagada && reloj.GetUtcNow() < ronda.FechaCierrePrevista) return false;

        await CerrarAsync(proyecto, delProyecto, recaudado, Sistema, metaPagada ? "Se pagó toda la meta." : "Llegó la fecha de cierre.", ct);
        return true;
    }

    /// <summary>El equipo puede adelantar el cierre solo si el mínimo ya está pagado: nadie pierde su lugar y el productor arranca antes.</summary>
    public async Task AdelantarCierreAsync(Guid proyectoId, string responsable, CancellationToken ct)
    {
        var proyecto = await db.Proyectos.FindAsync([proyectoId], ct)
            ?? throw new Configuration.NoEncontradoException(AccesoProyectos.NoEncontrado);
        var delProyecto = await db.Inversiones.Where(i => i.ProyectoId == proyectoId).ToListAsync(ct);
        var recaudado = delProyecto.Where(i => i.Estado == EstadoInversion.Pagada).Sum(i => i.MontoBs);
        if (recaudado < proyecto.FinanciamientoMinimoBs)
            throw new ReglaNegocioException($"Todavía no se alcanzó el financiamiento mínimo ({FormatoBolivia.FormatearBolivianos(proyecto.FinanciamientoMinimoBs)}): hay que esperar la fecha de cierre.");
        await CerrarAsync(proyecto, delProyecto, recaudado, responsable, "Cierre adelantado: el mínimo ya estaba pagado.", ct);
    }

    /// <summary>Lo usa el servicio de fondo: todas las rondas cuya fecha ya pasó.</summary>
    public async Task<int> CerrarVencidasAsync(CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow();
        var ids = await db.Rondas.Where(r => r.Estado == EstadoRonda.Abierta && r.FechaCierrePrevista <= ahora).Select(r => r.ProyectoId).ToListAsync(ct);
        foreach (var id in ids) await CerrarSiCorrespondeAsync(id, ct);
        return ids.Count;
    }

    private async Task CerrarAsync(ProyectoGanadero proyecto, List<Inversion> delProyecto, decimal recaudado, string responsable, string motivo, CancellationToken ct)
    {
        var financiada = recaudado >= proyecto.FinanciamientoMinimoBs;
        var enCurso = delProyecto.Where(i => i.Estado is EstadoInversion.Reservada or EstadoInversion.Firmada).ToList();
        enCurso.ForEach(i => i.MarcarVencida());
        foreach (var i in delProyecto.Where(i => i.Estado == EstadoInversion.Pagada))
        {
            if (financiada) i.FijarParticipacionDefinitiva(proyecto, recaudado);
            else
            {
                i.MarcarDevuelta();
                libro.Registrar(proyecto.Id, TipoMovimiento.Devolucion, i.MontoBs, "Devolución: la ronda cerró sin fondos", i.ReferenciaPago, i.Id);
            }
        }
        // El comando guarda todo junto: estado, ronda, inversiones, movimientos y bitácora.
        await ciclo.EjecutarAsync(new CerrarRondaProyecto(proyecto.Id, responsable, motivo, recaudado, reloj.GetUtcNow()), ct);

        foreach (var i in enCurso) await inversiones.AvisarLiberacionAsync(i, "la ronda del proyecto cerró.", ct);
        await notificador.AvisarInversionistasAsync(proyecto.Id,
            (canal, i) => new AvisoRonda(canal, proyecto.Nombre, financiada, i.MontoBs, i.ParticipacionPct ?? 0), ct);
    }
}
