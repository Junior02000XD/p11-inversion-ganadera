using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using P11.Api.Models;

namespace P11.Tests.Integration;

/// <summary>Pasos que repiten las pruebas del Sprint 3: financiar, comprar, trasladar, vender y liquidar.</summary>
public static class PasosCiclo
{
    public static string Hoy(int dias = 0) => DateTime.UtcNow.AddHours(-4).AddDays(dias).ToString("yyyy-MM-dd");

    public static Task<HttpClient> Analista(ApiFactory f) => Pasos.Autenticado(f, ApiFactory.Analista, ApiFactory.ClaveInterna);

    /// <summary>Formulario con archivo. Los datos van como texto; el archivo es un PNG o un PDF de prueba.</summary>
    public static MultipartFormDataContent Formulario(object datos, string? campoArchivo, bool pdf = false)
    {
        var form = new MultipartFormDataContent();
        foreach (var p in datos.GetType().GetProperties())
            if (p.GetValue(datos) is { } valor)
                form.Add(new StringContent(Convert.ToString(valor, System.Globalization.CultureInfo.InvariantCulture)!), p.Name);
        if (campoArchivo is null) return form;
        var archivo = new ByteArrayContent(pdf ? "%PDF-1.4 documento de prueba"u8.ToArray() : Pasos.Png());
        archivo.Headers.ContentType = new MediaTypeHeaderValue(pdf ? "application/pdf" : "image/png");
        form.Add(archivo, campoArchivo, pdf ? "doc.pdf" : "foto.png");
        return form;
    }

    public static async Task<JsonElement> Leer(HttpResponseMessage r)
    {
        var texto = await r.Content.ReadAsStringAsync();
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {texto}");
        return JsonSerializer.Deserialize<JsonElement>(texto);
    }

    public static async Task<string> Mensaje(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("mensaje").GetString()!;

    /// <summary>Un inversionista nuevo reserva, firma y paga.</summary>
    public static async Task<(HttpClient cliente, string correo, Guid inversion)> Invertir(ApiFactory f, Guid proyecto, decimal monto)
    {
        var (c, correo) = await PasosInversion.InversionistaVerificado(f);
        var id = await PasosInversion.ReservarYFirmar(f, c, correo, proyecto, monto);
        (await c.PostAsync($"/api/inversiones/{id}/pago", null)).EnsureSuccessStatusCode();
        (await c.PostAsJsonAsync($"/api/inversiones/{id}/pago/confirmar", new { aprobado = true })).EnsureSuccessStatusCode();
        return (c, correo, id);
    }

    public static async Task<Guid> Comprar(HttpClient analista, Guid proyecto, int cabezas, decimal costo)
    {
        var r = await analista.PostAsync($"/api/compras/{proyecto}/lotes", Formulario(new
        {
            fechaCompra = Hoy(-40), proveedor = "Hacienda San Antonio", cantidadCabezas = cabezas, pesoPromedioKg = 200, costoTotalBs = costo, caravanas = "SA-001 a SA-999",
        }, "factura", pdf: true));
        return (await Leer(r)).GetProperty("id").GetGuid();
    }

    public static Task<HttpResponseMessage> Trasladar(HttpClient analista, Guid lote, int enviadas, int recibidas, int venceEn = -37, string? guia = null) =>
        analista.PostAsync($"/api/compras/lotes/{lote}/traslados", Formulario(new
        {
            numeroGuia = guia ?? "GMA-" + Guid.NewGuid().ToString("N")[..8], fechaEmisionGuia = Hoy(-39), fechaVencimientoGuia = Hoy(venceEn), origen = "San Antonio",
            destino = "Predio del productor", fechaSalida = Hoy(-38), fechaLlegada = Hoy(-38), cabezasEnviadas = enviadas, cabezasRecibidas = recibidas,
        }, "guia", pdf: true));

    /// <summary>Proyecto de Bs 100.000 pagado por dos inversionistas (60 % y 40 %), con 10 cabezas en el predio.</summary>
    public static async Task<(Guid proyecto, HttpClient productor, HttpClient analista, (HttpClient cliente, string correo, Guid inversion) a, (HttpClient cliente, string correo, Guid inversion) b)>
        EnEjecucion(ApiFactory f, string nombre, string linea = "Engorde")
    {
        var (proyecto, productor) = await PasosInversion.ProyectoPublicadoConProductor(f, nombre, linea);
        var a = await Invertir(f, proyecto, 60_000);
        var b = await Invertir(f, proyecto, 40_000);
        var analista = await Analista(f);
        var lote = await Comprar(analista, proyecto, 10, 50_000);
        await Leer(await Trasladar(analista, lote, 10, 10));
        await Leer(await analista.PostAsync($"/api/compras/{proyecto}/iniciar", null));
        return (proyecto, productor, analista, a, b);
    }

    public static Task<HttpResponseMessage> Gastar(HttpClient productor, Guid proyecto, decimal monto) =>
        productor.PostAsync($"/api/cuentas/{proyecto}/gastos", Formulario(new { categoria = "Alimentacion", fecha = Hoy(-5), descripcion = "Silo y sales", montoBs = monto }, "comprobante", pdf: true));

    public static Task<HttpResponseMessage> Vender(HttpClient productor, Guid proyecto, int cabezas, decimal monto) =>
        productor.PostAsync($"/api/cuentas/{proyecto}/ventas", Formulario(new
        {
            tipo = "Ganado", fecha = Hoy(-1), comprador = "Frigorífico Oriental", cantidad = cabezas, montoBs = monto, numeroFactura = "F-" + Guid.NewGuid().ToString("N")[..6],
        }, "factura", pdf: true));

    public static Task<HttpResponseMessage> Avance(HttpClient productor, Guid proyecto, int cabezas, decimal peso, int dias = 0, Guid? id = null) =>
        productor.PostAsync($"/api/avances/{proyecto}", Formulario(new
        {
            id = id ?? Guid.NewGuid(), fechaMedicion = DateTimeOffset.UtcNow.AddDays(dias).AddMinutes(-5).ToString("O"), cabezasVivas = cabezas, pesoPromedioKg = peso,
            latitud = -16.3734m, longitud = -60.9608m, observaciones = "Buen apetito",
        }, "foto"));

    /// <summary>Vende las 10 cabezas, cierra el ciclo, calcula y aprueba. Devuelve la liquidación aprobada.</summary>
    public static async Task<JsonElement> LiquidacionAprobada(ApiFactory f, Guid proyecto, HttpClient productor, HttpClient analista, decimal venta, int cabezas = 10)
    {
        await Leer(await Vender(productor, proyecto, cabezas, venta));
        await Leer(await productor.PostAsync($"/api/cuentas/{proyecto}/cerrar-ciclo", null));
        await Leer(await analista.PostAsync($"/api/liquidaciones/{proyecto}/calcular", null));
        await Leer(await analista.PostAsync($"/api/liquidaciones/{proyecto}/aprobar/codigo", null));
        return await Leer(await analista.PostAsJsonAsync($"/api/liquidaciones/{proyecto}/aprobar", new { codigo = Pasos.UltimoOtp(f, ApiFactory.Analista) }));
    }

    public static async Task<JsonElement> MiPago(HttpClient inversionista) =>
        (await inversionista.GetFromJsonAsync<JsonElement>("/api/liquidaciones/mias"))[0].GetProperty("pagos")[0];

    public static async Task<HttpResponseMessage> Conformidad(ApiFactory f, HttpClient c, string correo, string cuenta = "4010557788")
    {
        var pago = (await MiPago(c)).GetProperty("id").GetGuid();
        await Leer(await c.PostAsync($"/api/liquidaciones/pagos/{pago}/codigo", null));
        return await c.PostAsJsonAsync($"/api/liquidaciones/pagos/{pago}/conformidad", new { codigo = Pasos.UltimoOtp(f, correo), banco = "Banco Unión", numeroCuenta = cuenta });
    }

    public static async Task<decimal> Saldo(HttpClient c, Guid proyecto) =>
        (await c.GetFromJsonAsync<JsonElement>($"/api/expedientes/{proyecto}/conciliacion")).GetProperty("saldoBs").GetDecimal();
}
