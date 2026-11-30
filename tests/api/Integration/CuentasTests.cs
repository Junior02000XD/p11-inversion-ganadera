using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace P11.Tests.Integration;

/// <summary>RF-23 y RNF-03: gastos, ventas y anulaciones conservan el saldo y la evidencia.</summary>
public class CuentasTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Un_gasto_mayor_que_el_saldo_da_409_y_no_mueve_dinero()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Gasto Sin Saldo");
        var saldo = await PasosCiclo.Saldo(analista, proyecto);

        var r = await PasosCiclo.Gastar(productor, proyecto, saldo + 1);

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(saldo, await PasosCiclo.Saldo(analista, proyecto));
        Assert.Empty((await Cuentas(productor, proyecto)).GetProperty("gastos").EnumerateArray());
    }

    [Fact]
    public async Task Un_gasto_o_venta_sin_comprobante_da_400_y_no_se_registra()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Sin Comprobante");
        var saldo = await PasosCiclo.Saldo(analista, proyecto);

        var gasto = await productor.PostAsync($"/api/cuentas/{proyecto}/gastos", PasosCiclo.Formulario(new
        {
            categoria = "Alimentacion", fecha = PasosCiclo.Hoy(-5), descripcion = "Silo sin comprobante", montoBs = 1_000,
        }, null));
        Assert.Equal(HttpStatusCode.BadRequest, gasto.StatusCode);
        var errorGasto = await gasto.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(errorGasto.GetProperty("errors").TryGetProperty("Comprobante", out _));

        var venta = await productor.PostAsync($"/api/cuentas/{proyecto}/ventas", PasosCiclo.Formulario(new
        {
            tipo = "Ganado", fecha = PasosCiclo.Hoy(-1), comprador = "Frigorífico Oriental", cantidad = 1, montoBs = 10_000, numeroFactura = "F-SIN-ARCHIVO",
        }, null));
        Assert.Equal(HttpStatusCode.BadRequest, venta.StatusCode);
        var errorVenta = await venta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(errorVenta.GetProperty("errors").TryGetProperty("Factura", out _));

        Assert.Equal(saldo, await PasosCiclo.Saldo(analista, proyecto));
        var cuentas = await Cuentas(productor, proyecto);
        Assert.Empty(cuentas.GetProperty("gastos").EnumerateArray());
        Assert.Empty(cuentas.GetProperty("ventas").EnumerateArray());
    }

    [Fact]
    public async Task Vender_mas_cabezas_de_las_disponibles_da_400()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Venta Sin Cabezas");
        var saldo = await PasosCiclo.Saldo(analista, proyecto);

        var r = await PasosCiclo.Vender(productor, proyecto, 11, 110_000); // Se compraron y recibieron 10.

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(saldo, await PasosCiclo.Saldo(analista, proyecto));
        Assert.Empty((await Cuentas(productor, proyecto)).GetProperty("ventas").EnumerateArray());
    }

    [Fact]
    public async Task Anular_un_gasto_da_200_restituye_el_saldo_y_conserva_la_evidencia()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Anular Gasto");
        var saldo = await PasosCiclo.Saldo(analista, proyecto);
        var cuentas = await PasosCiclo.Leer(await PasosCiclo.Gastar(productor, proyecto, 12_000));
        var gasto = cuentas.GetProperty("gastos")[0].GetProperty("id").GetGuid();
        var comprobante = cuentas.GetProperty("gastos")[0].GetProperty("comprobanteId").GetGuid();
        Assert.Equal(saldo - 12_000, await PasosCiclo.Saldo(analista, proyecto));

        var r = await productor.PostAsJsonAsync($"/api/cuentas/{proyecto}/gastos/{gasto}/anular", new { texto = "Comprobante duplicado" });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var anulado = (await PasosCiclo.Leer(r)).GetProperty("gastos").EnumerateArray().Single();
        Assert.Equal(gasto, anulado.GetProperty("id").GetGuid());
        Assert.Equal(comprobante, anulado.GetProperty("comprobanteId").GetGuid());
        Assert.Equal(JsonValueKind.String, anulado.GetProperty("fechaAnulacion").ValueKind);
        Assert.Equal("Comprobante duplicado", anulado.GetProperty("motivoAnulacion").GetString());
        Assert.Equal(saldo, await PasosCiclo.Saldo(analista, proyecto));
    }

    [Fact]
    public async Task Anular_dos_veces_el_mismo_gasto_da_409_y_no_reintegra_dos_veces()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Doble Anulacion");
        var saldo = await PasosCiclo.Saldo(analista, proyecto);
        var cuentas = await PasosCiclo.Leer(await PasosCiclo.Gastar(productor, proyecto, 10_000));
        var gasto = cuentas.GetProperty("gastos")[0].GetProperty("id").GetGuid();
        await PasosCiclo.Leer(await productor.PostAsJsonAsync($"/api/cuentas/{proyecto}/gastos/{gasto}/anular", new { texto = "Registro duplicado" }));

        var r = await productor.PostAsJsonAsync($"/api/cuentas/{proyecto}/gastos/{gasto}/anular", new { texto = "Segundo intento" });

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(saldo, await PasosCiclo.Saldo(analista, proyecto));
        Assert.Equal("Registro duplicado", (await Cuentas(productor, proyecto)).GetProperty("gastos")[0].GetProperty("motivoAnulacion").GetString());
    }

    [Fact]
    public async Task Anular_una_venta_cuyo_dinero_se_gasto_da_409_y_conserva_la_venta()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Venta Ya Gastada");
        var cuentas = await PasosCiclo.Leer(await PasosCiclo.Vender(productor, proyecto, 1, 10_000));
        var venta = cuentas.GetProperty("ventas")[0].GetProperty("id").GetGuid();
        // Quedan Bs 50.000 tras la compra; con la venta hay 60.000. Gastar 55.000 deja solo 5.000.
        await PasosCiclo.Leer(await PasosCiclo.Gastar(productor, proyecto, 55_000));
        Assert.Equal(5_000, await PasosCiclo.Saldo(analista, proyecto));

        var r = await productor.PostAsJsonAsync($"/api/cuentas/{proyecto}/ventas/{venta}/anular", new { texto = "Factura equivocada" });

        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Equal(5_000, await PasosCiclo.Saldo(analista, proyecto));
        Assert.Equal(JsonValueKind.Null, (await Cuentas(productor, proyecto)).GetProperty("ventas")[0].GetProperty("fechaAnulacion").ValueKind);
    }

    private static async Task<JsonElement> Cuentas(HttpClient productor, Guid proyecto) =>
        (await productor.GetFromJsonAsync<JsonElement>("/api/cuentas")).EnumerateArray()
        .Single(c => c.GetProperty("proyecto").GetProperty("id").GetGuid() == proyecto);
}
