using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using P11.Api.Models;
using P11.Api.Services.Rounds;

namespace P11.Tests.Integration;

/// <summary>RF-17: cierre de la ronda, con y sin el financiamiento mínimo.</summary>
public class RondasTests
{
    private static async Task CerrarVencidas(ApiFactory f)
    {
        using var scope = f.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<GestorRondas>().CerrarVencidasAsync(default);
    }

    [Fact]
    public async Task Sin_el_minimo_se_devuelven_todos_los_aportes_y_se_avisa()
    {
        using var f = new ApiFactoryConReloj();
        var proyecto = await PasosInversion.ProyectoPublicado(f, "Engorde Sin Fondos"); // mínimo: 50.000
        var (inv, correo, id) = await PasosCiclo.Invertir(f, proyecto, 20_000);

        f.Reloj.Advance(TimeSpan.FromDays(31));
        await CerrarVencidas(f);

        Assert.Equal("Devuelta", (await inv.GetFromJsonAsync<JsonElement>($"/api/inversiones/{id}")).GetProperty("estado").GetString());
        Assert.Equal("SinFondos", (await inv.GetFromJsonAsync<JsonElement>($"/api/rondas/{proyecto}")).GetProperty("estado").GetString());
        Assert.Contains(f.Correo.Para(correo), c => c.Asunto.Contains("te devolvemos"));
        Assert.Equal(0, await PasosCiclo.Saldo(inv, proyecto)); // RNF-09: entró y salió lo mismo
        var portafolio = await inv.GetFromJsonAsync<JsonElement>("/api/portafolio");
        Assert.Equal(20_000, portafolio.GetProperty("participaciones")[0].GetProperty("cobradoBs").GetDecimal());
    }

    [Fact]
    public async Task Con_el_minimo_las_participaciones_definitivas_suman_100()
    {
        using var f = new ApiFactoryConReloj();
        var proyecto = await PasosInversion.ProyectoPublicado(f, "Engorde Parcial"); // meta 100.000, mínimo 50.000
        var (clienteA, _, a) = await PasosCiclo.Invertir(f, proyecto, 45_000);
        var (clienteB, _, b) = await PasosCiclo.Invertir(f, proyecto, 15_000);

        f.Reloj.Advance(TimeSpan.FromDays(31));
        await CerrarVencidas(f);

        var ia = await clienteA.GetFromJsonAsync<JsonElement>($"/api/inversiones/{a}");
        var ib = await clienteB.GetFromJsonAsync<JsonElement>($"/api/inversiones/{b}");
        Assert.Equal(75, ia.GetProperty("participacionPct").GetDecimal()); // antes era 45 % de la meta
        Assert.Equal(25, ib.GetProperty("participacionPct").GetDecimal());
        Assert.True(ia.GetProperty("participacionDefinitiva").GetBoolean());
    }

    [Fact]
    public async Task Al_pagarse_toda_la_meta_la_ronda_cierra_sola_y_empieza_la_compra()
    {
        using var f = new ApiFactory();
        var proyecto = await PasosInversion.ProyectoPublicado(f, "Engorde Completo", meta: 5_000);
        var (inv, _, _) = await PasosCiclo.Invertir(f, proyecto, 5_000);

        var ronda = await inv.GetFromJsonAsync<JsonElement>($"/api/rondas/{proyecto}");
        Assert.Equal("Financiada", ronda.GetProperty("estado").GetString());
        Assert.Equal("EnCompraYTraslado", ronda.GetProperty("estadoProyecto").GetString());
        Assert.Equal(100, ronda.GetProperty("miParticipacionPct").GetDecimal());
    }

    [Fact]
    public async Task Adelantar_el_cierre_exige_el_minimo_pagado()
    {
        using var f = new ApiFactory();
        var proyecto = await PasosInversion.ProyectoPublicado(f, "Engorde Adelantado");
        var analista = await PasosCiclo.Analista(f);
        await PasosCiclo.Invertir(f, proyecto, 30_000);
        var r = await analista.PostAsync($"/api/rondas/{proyecto}/cerrar", null);
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("financiamiento mínimo", await PasosCiclo.Mensaje(r));

        await PasosCiclo.Invertir(f, proyecto, 20_000);
        Assert.Equal("Financiada", (await PasosCiclo.Leer(await analista.PostAsync($"/api/rondas/{proyecto}/cerrar", null))).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Una_reserva_en_curso_vence_cuando_cierra_la_ronda()
    {
        using var f = new ApiFactory();
        var proyecto = await PasosInversion.ProyectoPublicado(f, "Engorde Con Reserva");
        await PasosCiclo.Invertir(f, proyecto, 60_000);
        var (otro, correo) = await PasosInversion.InversionistaVerificado(f);
        var id = await PasosInversion.ReservarYFirmar(f, otro, correo, proyecto, 1_000);

        await PasosCiclo.Leer(await (await PasosCiclo.Analista(f)).PostAsync($"/api/rondas/{proyecto}/cerrar", null));

        Assert.Equal("Vencida", (await otro.GetFromJsonAsync<JsonElement>($"/api/inversiones/{id}")).GetProperty("estado").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await otro.PostAsJsonAsync($"/api/inversiones/{id}/pago/confirmar", new { aprobado = true })).StatusCode);
    }

    [Fact]
    public async Task Un_inversionista_no_puede_cerrar_la_ronda()
    {
        using var f = new ApiFactory();
        var proyecto = await PasosInversion.ProyectoPublicado(f, "Engorde Ajeno");
        var (inv, _, _) = await PasosCiclo.Invertir(f, proyecto, 60_000);
        Assert.Equal(HttpStatusCode.Forbidden, (await inv.PostAsync($"/api/rondas/{proyecto}/cerrar", null)).StatusCode);
    }
}
