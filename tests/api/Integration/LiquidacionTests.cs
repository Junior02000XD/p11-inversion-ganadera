using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using P11.Api.Services.Settlements;

namespace P11.Tests.Integration;

/// <summary>RF-22 (expediente), RF-23 a RF-25 (liquidación), RF-26 (portafolio) y RNF-09 (conciliación).</summary>
public class LiquidacionTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Ciclo_completo_hasta_que_todos_cobran_y_el_saldo_es_cero()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Ciclo Completo");
        await PasosCiclo.Leer(await PasosCiclo.Gastar(productor, proyecto, 30_000));
        // 100.000 aportados; costos 50.000 + 30.000; venta 100.000. Utilidad 20.000 − 5 % = 19.000; productor 30 % = 5.700.
        var l = await PasosCiclo.LiquidacionAprobada(f, proyecto, productor, analista, 100_000);
        Assert.Equal(1_000, l.GetProperty("comisionBs").GetDecimal());
        Assert.Equal(5_700, l.GetProperty("parteProductorBs").GetDecimal());
        Assert.Equal(113_300, l.GetProperty("totalInversionistasBs").GetDecimal());

        // El primero da su conformidad: todavía no cobra, falta el otro.
        Assert.Equal("Conforme", (await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, a.cliente, a.correo))).GetProperty("estado").GetString());
        Assert.Equal("Pagado", (await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, b.cliente, b.correo))).GetProperty("estado").GetString());

        var pagoA = await PasosCiclo.MiPago(a.cliente);
        Assert.Equal(67_980, pagoA.GetProperty("montoBs").GetDecimal()); // 60 % de 113.300
        Assert.StartsWith("CL-", pagoA.GetProperty("codigoConstancia").GetString());
        Assert.Equal(0, await PasosCiclo.Saldo(analista, proyecto));

        var portafolio = await a.cliente.GetFromJsonAsync<JsonElement>("/api/portafolio");
        Assert.Equal(0, portafolio.GetProperty("invertidoActivoBs").GetDecimal());
        Assert.Equal(7_980, portafolio.GetProperty("resultadoBs").GetDecimal());
        Assert.Equal("Liquidado", portafolio.GetProperty("participaciones")[0].GetProperty("estadoProyecto").GetString());

        // RF-22: el expediente de cierre tiene todos los hechos en orden.
        var expediente = await a.cliente.GetFromJsonAsync<JsonElement>($"/api/expedientes/{proyecto}");
        Assert.True(expediente.GetProperty("esVersionDeCierre").GetBoolean());
        var fechas = expediente.GetProperty("cronologia").EnumerateArray().Select(e => e.GetProperty("fecha").GetDateTimeOffset()).ToList();
        Assert.Equal(fechas.Order(), fechas);
        var tipos = expediente.GetProperty("cronologia").EnumerateArray().Select(e => e.GetProperty("tipo").GetString()).ToHashSet();
        Assert.Superset(new HashSet<string?> { "Contrato", "Ronda", "Compra", "Traslado", "Gasto", "Venta", "Liquidacion" }, tipos);
    }

    [Fact]
    public async Task Con_perdida_no_hay_comision_y_el_capital_baja_a_prorrata()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Con Pérdida");
        var l = await PasosCiclo.LiquidacionAprobada(f, proyecto, productor, analista, 30_000); // costó 50.000
        Assert.Equal(0, l.GetProperty("comisionBs").GetDecimal());
        Assert.Equal(0, l.GetProperty("parteProductorBs").GetDecimal());
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, a.cliente, a.correo));
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, b.cliente, b.correo));
        Assert.Equal(48_000, (await PasosCiclo.MiPago(a.cliente)).GetProperty("montoBs").GetDecimal()); // 60.000 − 60 % de 20.000
        Assert.Equal(0, await PasosCiclo.Saldo(analista, proyecto));
    }

    [Fact]
    public async Task No_se_cierra_el_ciclo_con_animales_sin_vender_ni_justificar()
    {
        var (proyecto, productor, _, _, _) = await PasosCiclo.EnEjecucion(f, "Faltan Animales");
        await PasosCiclo.Leer(await PasosCiclo.Vender(productor, proyecto, 8, 80_000));
        var r = await productor.PostAsync($"/api/cuentas/{proyecto}/cerrar-ciclo", null);
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("Quedan 2 cabezas", await PasosCiclo.Mensaje(r));
        Assert.Equal(HttpStatusCode.BadRequest, (await PasosCiclo.Vender(productor, proyecto, 3, 10_000)).StatusCode);
    }

    [Fact]
    public async Task Sin_aprobacion_no_se_cobra_y_sin_codigo_no_se_aprueba()
    {
        var (proyecto, productor, analista, a, _) = await PasosCiclo.EnEjecucion(f, "Sin Aprobar");
        await PasosCiclo.Leer(await PasosCiclo.Vender(productor, proyecto, 10, 90_000));
        await PasosCiclo.Leer(await productor.PostAsync($"/api/cuentas/{proyecto}/cerrar-ciclo", null));
        var l = await PasosCiclo.Leer(await analista.PostAsync($"/api/liquidaciones/{proyecto}/calcular", null));

        Assert.Equal(0, (await a.cliente.GetFromJsonAsync<JsonElement>("/api/liquidaciones/mias")).GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await analista.PostAsJsonAsync($"/api/liquidaciones/{proyecto}/aprobar", new { codigo = "000000" })).StatusCode);
        var pago = l.GetProperty("pagos").EnumerateArray().First(p => p.GetProperty("inversionId").GetGuid() == a.inversion).GetProperty("id").GetGuid();
        await PasosCiclo.Leer(await a.cliente.PostAsync($"/api/liquidaciones/pagos/{pago}/codigo", null));
        var r = await a.cliente.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/conformidad", new { codigo = Pasos.UltimoOtp(f, a.correo), banco = "BNB", numeroCuenta = "123456" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        // RF-06: el productor no aprueba liquidaciones.
        Assert.Equal(HttpStatusCode.Forbidden, (await productor.PostAsJsonAsync($"/api/liquidaciones/{proyecto}/aprobar", new { codigo = "000000" })).StatusCode);
    }

    [Fact]
    public async Task Un_reclamo_frena_los_pagos_y_si_procede_se_recalcula_otra_version()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Con Reclamo");
        await PasosCiclo.Leer(await PasosCiclo.Gastar(productor, proyecto, 30_000));
        await PasosCiclo.LiquidacionAprobada(f, proyecto, productor, analista, 100_000);

        var pago = (await PasosCiclo.MiPago(a.cliente)).GetProperty("id").GetGuid();
        await PasosCiclo.Leer(await a.cliente.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/reclamo", new { texto = "El gasto de alimentación está duplicado" }));
        var frenado = await PasosCiclo.Conformidad(f, b.cliente, b.correo);
        Assert.Equal(HttpStatusCode.Conflict, frenado.StatusCode);
        Assert.Contains("reclamo en revisión", await PasosCiclo.Mensaje(frenado));

        await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/reclamo/respuesta", new { aceptar = true, texto = "El comprobante estaba repetido" }));

        // El productor anula el gasto (queda la evidencia), registra el correcto y vuelve a cerrar.
        var cuentas = (await productor.GetFromJsonAsync<JsonElement>("/api/cuentas"))[0];
        Assert.Contains("repetido", cuentas.GetProperty("observaciones").GetString());
        var gasto = cuentas.GetProperty("gastos")[0].GetProperty("id").GetGuid();
        await PasosCiclo.Leer(await productor.PostAsJsonAsync($"/api/cuentas/{proyecto}/gastos/{gasto}/anular", new { texto = "Comprobante repetido" }));
        await PasosCiclo.Leer(await PasosCiclo.Gastar(productor, proyecto, 15_000));
        await PasosCiclo.Leer(await productor.PostAsync($"/api/cuentas/{proyecto}/cerrar-ciclo", null));
        var v2 = await PasosCiclo.Leer(await analista.PostAsync($"/api/liquidaciones/{proyecto}/calcular", null));
        Assert.Equal(2, v2.GetProperty("version").GetInt32());
        Assert.Equal(65_000, v2.GetProperty("costosBs").GetDecimal());

        await PasosCiclo.Leer(await analista.PostAsync($"/api/liquidaciones/{proyecto}/aprobar/codigo", null));
        await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/liquidaciones/{proyecto}/aprobar", new { codigo = Pasos.UltimoOtp(f, ApiFactory.Analista) }));
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, a.cliente, a.correo));
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, b.cliente, b.correo));
        Assert.Equal(0, await PasosCiclo.Saldo(analista, proyecto));
    }

    [Fact]
    public async Task Un_reclamo_improcedente_deja_seguir_la_liquidacion()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Reclamo Improcedente");
        await PasosCiclo.LiquidacionAprobada(f, proyecto, productor, analista, 90_000);
        var pago = (await PasosCiclo.MiPago(a.cliente)).GetProperty("id").GetGuid();
        await PasosCiclo.Leer(await a.cliente.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/reclamo", new { texto = "Esperaba más" }));
        await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/reclamo/respuesta", new { aceptar = false, texto = "La factura coincide" }));
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, b.cliente, b.correo));
        Assert.Equal("Pagado", (await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, a.cliente, a.correo))).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Si_la_transferencia_falla_se_avisa_y_se_reintenta_con_otra_cuenta()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Pago Fallido");
        await PasosCiclo.LiquidacionAprobada(f, proyecto, productor, analista, 90_000);
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, a.cliente, a.correo));
        var fallido = await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, b.cliente, b.correo, "4010550000"));
        Assert.Equal("Fallido", fallido.GetProperty("estado").GetString());
        Assert.Contains(f.Correo.Para(b.correo), c => c.Asunto.Contains("No pudimos pagarte"));
        Assert.NotEqual(0, await PasosCiclo.Saldo(analista, proyecto));

        Assert.Equal("Pagado", (await PasosCiclo.Leer(await PasosCiclo.Conformidad(f, b.cliente, b.correo, "4010557799"))).GetProperty("estado").GetString());
        Assert.Equal(0, await PasosCiclo.Saldo(analista, proyecto));
    }

    [Fact]
    public async Task Al_terminar_el_plazo_queda_firme_y_quien_dio_conformidad_cobra()
    {
        using var fr = new ApiFactoryConReloj();
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(fr, "Plazo Vencido");
        await PasosCiclo.LiquidacionAprobada(fr, proyecto, productor, analista, 90_000);
        await PasosCiclo.Leer(await PasosCiclo.Conformidad(fr, a.cliente, a.correo));

        fr.Reloj.Advance(TimeSpan.FromDays(6));
        using (var scope = fr.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<GestorLiquidaciones>().RevisarPlazosAsync(default);

        var (ca, cb) = (a.cliente, b.cliente);
        Assert.Equal("Pagado", (await PasosCiclo.MiPago(ca)).GetProperty("estado").GetString());
        // El que no respondió ya no puede reclamar, pero sí cobrar.
        var pago = (await PasosCiclo.MiPago(cb)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await cb.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/reclamo", new { texto = "Tarde" })).StatusCode);
        Assert.Equal("Pagado", (await PasosCiclo.Leer(await PasosCiclo.Conformidad(fr, cb, b.correo))).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Cada_inversionista_ve_solo_su_pago_y_un_ajeno_no_ve_el_expediente()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Privacidad");
        await PasosCiclo.LiquidacionAprobada(f, proyecto, productor, analista, 90_000);
        var pagos = (await a.cliente.GetFromJsonAsync<JsonElement>("/api/liquidaciones/mias"))[0].GetProperty("pagos");
        Assert.Equal(1, pagos.GetArrayLength());

        var pagoDeB = (await PasosCiclo.MiPago(b.cliente)).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await a.cliente.PostAsync($"/api/liquidaciones/pagos/{pagoDeB}/codigo", null)).StatusCode);

        var contratos = (await a.cliente.GetFromJsonAsync<JsonElement>($"/api/expedientes/{proyecto}")).GetProperty("cronologia").EnumerateArray()
            .Count(e => e.GetProperty("tipo").GetString() == "Contrato");
        Assert.Equal(1, contratos);

        var (ajeno, _) = await PasosInversion.InversionistaVerificado(f);
        Assert.Equal(HttpStatusCode.NotFound, (await ajeno.GetAsync($"/api/expedientes/{proyecto}")).StatusCode);
    }

    [Fact]
    public async Task El_inversionista_abre_la_evidencia_de_su_proyecto_y_un_ajeno_no()
    {
        var (proyecto, _, _, a, _) = await PasosCiclo.EnEjecucion(f, "Evidencias");
        var doc = (await a.cliente.GetFromJsonAsync<JsonElement>($"/api/expedientes/{proyecto}")).GetProperty("documentos")[0].GetProperty("documentoId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await a.cliente.GetAsync($"/api/expedientes/documentos/{doc}")).StatusCode);
        var (ajeno, _) = await PasosInversion.InversionistaVerificado(f);
        Assert.Equal(HttpStatusCode.NotFound, (await ajeno.GetAsync($"/api/expedientes/documentos/{doc}")).StatusCode);
    }
}
