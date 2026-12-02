namespace P11.Api.Services;

using P11.Api.Services.Investments;
using P11.Api.Services.Rounds;
using P11.Api.Services.Settlements;

/// <summary>
/// Servicio de fondo: cada minuto libera las reservas sin pago (RF-15), cierra las rondas que llegaron a su fecha (RF-17)
/// y deja firmes las liquidaciones cuyo plazo de reclamo terminó (RF-24).
/// </summary>
public class RevisionPeriodica(IServiceScopeFactory scopes, ILogger<RevisionPeriodica> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var temporizador = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            await EjecutarAsync("reservas vencidas", sp => sp.GetRequiredService<GestorInversiones>().MarcarReservasVencidasAsync(ct), ct);
            await EjecutarAsync("rondas por cerrar", sp => sp.GetRequiredService<GestorRondas>().CerrarVencidasAsync(ct), ct);
            await EjecutarAsync("liquidaciones firmes", sp => sp.GetRequiredService<GestorLiquidaciones>().RevisarPlazosAsync(ct), ct);
        }
        while (await temporizador.WaitForNextTickAsync(ct));
    }

    // Cada tarea con su propio alcance: si una falla, las demás corren igual.
    private async Task EjecutarAsync(string tarea, Func<IServiceProvider, Task<int>> accion, CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var cantidad = await accion(scope.ServiceProvider);
            if (cantidad > 0) log.LogInformation("Revisión periódica: {Cantidad} {Tarea}", cantidad, tarea);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            log.LogError(ex, "Falló la revisión de {Tarea}", tarea);
        }
    }
}
