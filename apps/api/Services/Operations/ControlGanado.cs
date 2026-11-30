using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Models.Operations;
using P11.Api.Models.Settlements;

namespace P11.Api.Services.Operations;

/// <summary>Calcula cuántos animales hay en el predio a partir de los traslados, las incidencias y las ventas.</summary>
public class ControlGanado(AppDbContext db)
{
    public async Task<ExistenciasGanado> CalcularAsync(Guid proyectoId, CancellationToken ct, DateOnly? hasta = null)
    {
        var lotes = await db.Lotes.Where(l => l.ProyectoId == proyectoId).ToListAsync(ct);
        var incidencias = await db.Incidencias.Where(i => i.ProyectoId == proyectoId).ToListAsync(ct);
        var ventas = await db.Ventas.Where(v => v.ProyectoId == proyectoId && v.Tipo == TipoVenta.Ganado && v.FechaAnulacion == null).ToListAsync(ct);
        return new ExistenciasGanado(
            lotes.SelectMany(l => l.Traslados).Where(t => hasta == null || t.FechaLlegada <= hasta).Sum(t => t.CabezasRecibidas),
            incidencias.Where(i => hasta == null || i.FechaOcurrencia <= hasta).Sum(i => i.CabezasPerdidas),
            ventas.Where(v => hasta == null || v.Fecha <= hasta).Sum(v => (int)v.Cantidad));
    }
}
