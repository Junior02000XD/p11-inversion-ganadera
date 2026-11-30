using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P11.Api.Data;
using P11.Api.Models.Finance;
using P11.Api.Models.Projects;

namespace P11.Tests.Integration;

/// <summary>RNF-03: lo registrado en el libro de dinero y en la bitácora no se cambia; una corrección es una fila nueva.</summary>
public class InmodificablesTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Un_movimiento_de_dinero_no_se_modifica_ni_se_borra()
    {
        await PasosCiclo.EnEjecucion(f, "Dinero Fijo");
        await IntentarAsync(async db => db.Entry(await db.Movimientos.FirstAsync()).Property(m => m.MontoBs).CurrentValue = 1);
        await IntentarAsync(async db => db.Movimientos.Remove(await db.Movimientos.FirstAsync()));
        using var scope = f.Services.CreateScope();
        Assert.All(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Movimientos.ToListAsync(), m => Assert.NotEqual(1, m.MontoBs));
    }

    [Fact]
    public async Task La_bitacora_del_proyecto_no_se_modifica()
    {
        await PasosCiclo.EnEjecucion(f, "Bitácora Fija");
        await IntentarAsync(async db => db.Entry(await db.Set<HistorialProyecto>().FirstAsync()).Property(h => h.Motivo).CurrentValue = "otro motivo");
    }

    private async Task IntentarAsync(Func<AppDbContext, Task> cambio)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await cambio(db);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        Assert.Contains("RNF-03", error.Message);
    }
}
