using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using P11.Api.Models;

namespace P11.Tests.Integration;

/// <summary>RNF-11 (compra y GMA), RF-18 y RF-19 (avances), RF-20 y RF-21 (incidencias y seguro).</summary>
public class OperacionTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private async Task<(Guid proyecto, HttpClient analista)> Financiado(string nombre)
    {
        var proyecto = await PasosInversion.ProyectoPublicado(f, nombre);
        await PasosCiclo.Invertir(f, proyecto, 100_000);
        return (proyecto, await PasosCiclo.Analista(f));
    }

    [Fact]
    public async Task No_se_compra_con_dinero_que_el_proyecto_no_tiene()
    {
        var (proyecto, analista) = await Financiado("Compra Cara");
        var r = await analista.PostAsync($"/api/compras/{proyecto}/lotes", PasosCiclo.Formulario(new
        {
            fechaCompra = PasosCiclo.Hoy(), proveedor = "Hacienda", cantidadCabezas = 10, pesoPromedioKg = 200, costoTotalBs = 100_001, caravanas = "1-10",
        }, "factura", pdf: true));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("disponibles", await PasosCiclo.Mensaje(r));
    }

    [Fact]
    public async Task En_engorde_no_se_compran_mas_cabezas_de_las_declaradas()
    {
        // El proyecto de prueba declara 100 cabezas.
        var (proyecto, analista) = await Financiado("Compra De Mas");
        await PasosCiclo.Comprar(analista, proyecto, 60, 30_000);
        var r = await analista.PostAsync($"/api/compras/{proyecto}/lotes", PasosCiclo.Formulario(new
        {
            fechaCompra = PasosCiclo.Hoy(), proveedor = "Hacienda", cantidadCabezas = 41, pesoPromedioKg = 200, costoTotalBs = 20_000, caravanas = "1-41",
        }, "factura", pdf: true));
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("quedan 40", await PasosCiclo.Mensaje(r));
        await PasosCiclo.Comprar(analista, proyecto, 40, 20_000);
    }

    [Fact]
    public async Task Sin_factura_o_sin_proveedor_la_compra_responde_400()
    {
        var (proyecto, analista) = await Financiado("Compra Incompleta");
        var r = await analista.PostAsync($"/api/compras/{proyecto}/lotes", PasosCiclo.Formulario(new
        {
            fechaCompra = PasosCiclo.Hoy(), proveedor = "Hacienda", cantidadCabezas = 10, pesoPromedioKg = 200, costoTotalBs = 1000, caravanas = "1-10",
        }, null));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("Factura", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_traslado_sin_guia_o_con_la_guia_vencida_no_se_registra()
    {
        var (proyecto, analista) = await Financiado("Guia Vencida");
        var lote = await PasosCiclo.Comprar(analista, proyecto, 10, 50_000);

        var vencida = await PasosCiclo.Trasladar(analista, lote, 10, 10, venceEn: -39);
        Assert.Equal(HttpStatusCode.Conflict, vencida.StatusCode);
        Assert.Contains("no estaba vigente", await PasosCiclo.Mensaje(vencida));

        var demasiadas = await PasosCiclo.Trasladar(analista, lote, 11, 11);
        Assert.Equal(HttpStatusCode.Conflict, demasiadas.StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await analista.PostAsync($"/api/compras/{proyecto}/iniciar", null)).StatusCode);
    }

    [Fact]
    public async Task La_misma_guia_no_sirve_para_dos_traslados()
    {
        var (proyecto, analista) = await Financiado("Guia Repetida");
        var lote = await PasosCiclo.Comprar(analista, proyecto, 10, 50_000);
        await PasosCiclo.Leer(await PasosCiclo.Trasladar(analista, lote, 5, 5, guia: "GMA-000777"));
        Assert.Equal(HttpStatusCode.BadRequest, (await PasosCiclo.Trasladar(analista, lote, 5, 5, guia: "GMA-000777")).StatusCode);
    }

    [Fact]
    public async Task Reenviar_el_mismo_avance_no_lo_duplica()
    {
        var (proyecto, productor, _, _, _) = await PasosCiclo.EnEjecucion(f, "Avance Repetido");
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Created, (await PasosCiclo.Avance(productor, proyecto, 10, 200, id: id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PasosCiclo.Avance(productor, proyecto, 10, 200, id: id)).StatusCode);
        Assert.Equal(1, (await productor.GetFromJsonAsync<JsonElement>($"/api/avances?proyectoId={proyecto}")).GetArrayLength());
    }

    [Theory]
    [InlineData(10, 215, "Aceptado")] // 1 kg por día: normal
    [InlineData(10, 260, "Observado")] // 4 kg por día: imposible
    [InlineData(9, 215, "Observado")] // falta una cabeza sin incidencia
    public async Task Un_avance_fuera_de_rango_queda_observado(int cabezas, decimal peso, string esperado)
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Avance " + peso + cabezas);
        await PasosCiclo.Leer(await PasosCiclo.Avance(productor, proyecto, 10, 200, dias: -15));
        var avance = await PasosCiclo.Leer(await PasosCiclo.Avance(productor, proyecto, cabezas, peso));
        Assert.Equal(esperado, avance.GetProperty("estado").GetString());
        if (esperado == "Aceptado") return;

        var id = avance.GetProperty("id").GetGuid();
        var revisado = await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/avances/{id}/revision", new { aceptar = false, texto = "Error de balanza" }));
        Assert.Equal("Descartado", revisado.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Un_avance_sin_foto_o_sin_ubicacion_responde_400()
    {
        var (proyecto, productor, _, _, _) = await PasosCiclo.EnEjecucion(f, "Avance Incompleto");
        var datos = new { id = Guid.NewGuid(), fechaMedicion = DateTimeOffset.UtcNow.ToString("O"), cabezasVivas = 10, pesoPromedioKg = 200 };
        var r = await productor.PostAsync($"/api/avances/{proyecto}", PasosCiclo.Formulario(datos, null));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("ubicación", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Otro_productor_no_puede_registrar_en_un_proyecto_ajeno()
    {
        var (proyecto, _, _, _, _) = await PasosCiclo.EnEjecucion(f, "Avance Ajeno");
        var otro = await Pasos.UsuarioConfirmado(f, Roles.Productor);
        Assert.Equal(HttpStatusCode.NotFound, (await PasosCiclo.Avance(otro, proyecto, 10, 200)).StatusCode);
    }

    private static Task<HttpResponseMessage> Reportar(HttpClient productor, Guid proyecto, string tipo = "Mortalidad", int cabezas = 1, decimal gasto = 800) =>
        productor.PostAsync($"/api/incidencias/{proyecto}", PasosCiclo.Formulario(new
        {
            tipo, fechaOcurrencia = PasosCiclo.Hoy(-2), cabezasAfectadas = cabezas, descripcion = "Neumonía", gastoExtraordinarioBs = gasto,
        }, "evidencia"));

    [Fact]
    public async Task Una_incidencia_avisa_a_los_inversionistas_y_baja_las_cabezas_vivas()
    {
        var (proyecto, productor, analista, a, b) = await PasosCiclo.EnEjecucion(f, "Con Incidencia");
        var id = (await PasosCiclo.Leer(await Reportar(productor, proyecto))).GetProperty("id").GetGuid();
        Assert.Contains(f.Correo.Para(a.correo), c => c.Asunto.Contains("Incidencia"));
        Assert.Contains(f.Correo.Para(b.correo), c => c.Asunto.Contains("Incidencia"));

        // Sin certificado no se valida; con certificado sí, y el gasto sale del saldo.
        var sin = await analista.PostAsJsonAsync($"/api/incidencias/{id}/resolucion", new { aceptar = true, texto = "ok" });
        Assert.Equal(HttpStatusCode.Conflict, sin.StatusCode);
        await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/incidencias/{id}/solicitar-informe", new { texto = "Adjunta el certificado" }));
        await PasosCiclo.Leer(await productor.PostAsync($"/api/incidencias/{id}/certificado", PasosCiclo.Formulario(new { }, "archivo", pdf: true)));
        var saldo = await PasosCiclo.Saldo(productor, proyecto);
        var r = await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/incidencias/{id}/resolucion", new { aceptar = true, texto = "Certificado conforme" }));
        Assert.Equal("Validada", r.GetProperty("estado").GetString());
        Assert.Equal(saldo - 800, await PasosCiclo.Saldo(productor, proyecto));

        // 9 cabezas ahora es lo esperado.
        Assert.Equal("Aceptado", (await PasosCiclo.Leer(await PasosCiclo.Avance(productor, proyecto, 9, 205))).GetProperty("estado").GetString());

        // RF-21: el seguro paga y la indemnización entra al proyecto.
        await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/incidencias/{id}/reclamo", new { aseguradora = "Seguros del Oriente", numeroPoliza = "POL-1", montoReclamadoBs = 4_000 }));
        var respuesta = await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/incidencias/{id}/reclamo/respuesta", new { pagado = true, montoIndemnizadoBs = 3_500, respuesta = "Cubierto" }));
        Assert.Equal("Pagado", respuesta.GetProperty("reclamo").GetProperty("estado").GetString());
        Assert.Equal(saldo - 800 + 3_500, await PasosCiclo.Saldo(productor, proyecto));
    }

    [Fact]
    public async Task Una_incidencia_descartada_devuelve_las_cabezas()
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, "Incidencia Falsa");
        var id = (await PasosCiclo.Leer(await Reportar(productor, proyecto, "Robo", 2))).GetProperty("id").GetGuid();
        await PasosCiclo.Leer(await analista.PostAsJsonAsync($"/api/incidencias/{id}/resolucion", new { aceptar = false, texto = "Aparecieron en el potrero vecino" }));
        Assert.Equal("Aceptado", (await PasosCiclo.Leer(await PasosCiclo.Avance(productor, proyecto, 10, 205))).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task No_se_reportan_mas_cabezas_de_las_que_hay()
    {
        var (proyecto, productor, _, _, _) = await PasosCiclo.EnEjecucion(f, "Incidencia Grande");
        Assert.Equal(HttpStatusCode.BadRequest, (await Reportar(productor, proyecto, cabezas: 11)).StatusCode);
    }
}
