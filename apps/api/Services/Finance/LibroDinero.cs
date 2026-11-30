using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Models.Finance;

namespace P11.Api.Services.Finance;

/// <summary>RNF-09: registra cada movimiento de dinero y calcula el saldo del proyecto a partir de ellos.</summary>
public class LibroDinero(AppDbContext db, TimeProvider reloj)
{
    public void Registrar(Guid proyectoId, TipoMovimiento tipo, decimal montoBs, string descripcion, string? referencia = null, Guid? inversionId = null) =>
        db.Movimientos.Add(MovimientoDinero.Registrar(proyectoId, tipo, montoBs, reloj.GetUtcNow(), descripcion, referencia, inversionId));

    public async Task<decimal> CalcularSaldoAsync(Guid proyectoId, CancellationToken ct) =>
        (await db.Movimientos.Where(m => m.ProyectoId == proyectoId).ToListAsync(ct)).Sum(m => m.MontoConSigno);

    /// <summary>No se gasta dinero que el proyecto no tiene.</summary>
    public async Task ValidarSaldoAsync(Guid proyectoId, decimal montoBs, CancellationToken ct)
    {
        var saldo = await CalcularSaldoAsync(proyectoId, ct);
        if (montoBs > saldo)
            throw new ReglaNegocioException($"El proyecto tiene {FormatoBolivia.FormatearBolivianos(saldo)} disponibles y esto cuesta {FormatoBolivia.FormatearBolivianos(montoBs)}.");
    }
}
