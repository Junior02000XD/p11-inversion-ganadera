using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace P11.Tests.Integration;

/// <summary>RF-18 y RF-19: compara cada avance con las existencias y el último control válido.</summary>
public class AvancesTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Una_variacion_de_litros_mayor_al_treinta_por_ciento_queda_observada()
    {
        var (proyecto, productor, _) = await LecheriaEnEjecucion("Litros fuera de rango");
        var anterior = await PasosCiclo.Leer(await Registrar(productor, proyecto, 10, 450, DateTimeOffset.UtcNow.AddDays(-5)));
        Assert.Equal("Aceptado", anterior.GetProperty("estado").GetString());

        var nuevo = await PasosCiclo.Leer(await Registrar(productor, proyecto, 10, 600, DateTimeOffset.UtcNow.AddDays(-4)));

        Assert.Equal("Observado", nuevo.GetProperty("estado").GetString());
        Assert.Contains("30", nuevo.GetProperty("motivoObservacion").GetString());
    }

    [Fact]
    public async Task Un_conteo_de_cabezas_distinto_de_las_existencias_queda_observado()
    {
        var (proyecto, productor, _) = await LecheriaEnEjecucion("Cabezas que no coinciden");

        var avance = await PasosCiclo.Leer(await Registrar(productor, proyecto, 9, 450, DateTimeOffset.UtcNow.AddDays(-3)));

        Assert.Equal("Observado", avance.GetProperty("estado").GetString());
        Assert.Contains("deberían ser 10", avance.GetProperty("motivoObservacion").GetString());
    }

    [Fact]
    public async Task Una_fecha_anterior_al_ultimo_control_queda_observada()
    {
        var (proyecto, productor, _) = await LecheriaEnEjecucion("Fecha anterior al control");
        await PasosCiclo.Leer(await Registrar(productor, proyecto, 10, 450, DateTimeOffset.UtcNow.AddDays(-4)));

        var anterior = await PasosCiclo.Leer(await Registrar(productor, proyecto, 10, 450, DateTimeOffset.UtcNow.AddDays(-5)));

        Assert.Equal("Observado", anterior.GetProperty("estado").GetString());
        Assert.Contains("anterior al último control", anterior.GetProperty("motivoObservacion").GetString());
    }

    [Fact]
    public async Task El_analista_puede_validar_un_avance_observado()
    {
        var (proyecto, productor, analista) = await LecheriaEnEjecucion("Validar avance observado");
        var id = await CrearObservado(productor, proyecto);

        var revisado = await PasosCiclo.Leer(await analista.PostAsJsonAsync(
            $"/api/avances/{id}/revision", new { aceptar = true, texto = "Conteo comprobado en el predio." }));

        Assert.Equal("Validado", revisado.GetProperty("estado").GetString());
        Assert.Equal("Conteo comprobado en el predio.", revisado.GetProperty("comentarioRevision").GetString());
    }

    [Fact]
    public async Task El_analista_puede_descartar_un_avance_observado()
    {
        var (proyecto, productor, analista) = await LecheriaEnEjecucion("Descartar avance observado");
        var id = await CrearObservado(productor, proyecto);

        var revisado = await PasosCiclo.Leer(await analista.PostAsJsonAsync(
            $"/api/avances/{id}/revision", new { aceptar = false, texto = "La medición no corresponde al lote." }));

        Assert.Equal("Descartado", revisado.GetProperty("estado").GetString());
        Assert.Equal("La medición no corresponde al lote.", revisado.GetProperty("comentarioRevision").GetString());
    }

    [Fact]
    public async Task Un_inversionista_no_puede_registrar_un_avance()
    {
        var (proyecto, _, _, inversionista, _) = await PasosCiclo.EnEjecucion(f, "Rol para avances", "Lecheria");

        var respuesta = await Registrar(inversionista.cliente, proyecto, 10, 450, DateTimeOffset.UtcNow.AddDays(-1));

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    private async Task<(Guid proyecto, HttpClient productor, HttpClient analista)> LecheriaEnEjecucion(string nombre)
    {
        var (proyecto, productor, analista, _, _) = await PasosCiclo.EnEjecucion(f, nombre, "Lecheria");
        return (proyecto, productor, analista);
    }

    private static async Task<Guid> CrearObservado(HttpClient productor, Guid proyecto)
    {
        var avance = await PasosCiclo.Leer(await Registrar(productor, proyecto, 9, 450, DateTimeOffset.UtcNow.AddDays(-2)));
        Assert.Equal("Observado", avance.GetProperty("estado").GetString());
        return avance.GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> Registrar(HttpClient productor, Guid proyecto, int cabezas, decimal litros, DateTimeOffset fecha) =>
        productor.PostAsync($"/api/avances/{proyecto}", PasosCiclo.Formulario(new
        {
            id = Guid.NewGuid(), fechaMedicion = fecha.ToString("O"), cabezasVivas = cabezas, litrosPorDia = litros,
            latitud = -16.3734m, longitud = -60.9608m, observaciones = "Control de prueba",
        }, "foto"));
}
