package bo.bovium.app.data.repository;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertTrue;

import org.junit.After;
import org.junit.Before;
import org.junit.Test;

import java.util.List;

import bo.bovium.app.core.ProveedorToken;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.data.remote.ClienteApi;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.modelo.Simulacion;
import bo.bovium.app.modelo.SupuestosSimulacion;
import okhttp3.mockwebserver.MockResponse;
import okhttp3.mockwebserver.MockWebServer;

/** Catálogo contra un servidor falso: éxito, sin conexión y error de regla. */
public class CatalogoRepositorioImplTest {

    private MockWebServer servidor;
    private boolean apagado;

    @Before
    public void arrancar() throws Exception {
        servidor = new MockWebServer();
        servidor.start();
        apagado = false;
    }

    @After
    public void apagar() throws Exception {
        if (!apagado) servidor.shutdown();
    }

    private CatalogoRepositorioImpl repositorio() {
        ProveedorToken sinSesion = new ProveedorToken() {
            @Override public String token() { return null; }
            @Override public void sesionVencida() { }
        };
        return new CatalogoRepositorioImpl(ClienteApi.crear(servidor.url("/").toString(), sinSesion));
    }

    @Test
    public void listarDevuelveProyectos() {
        servidor.enqueue(new MockResponse().setBody(
                "[{\"id\":\"p1\",\"nombre\":\"Pailón\",\"linea\":\"Engorde\","
                        + "\"metaBs\":100000,\"porcentajeFinanciado\":40.5}]"));
        Resultado<List<ProyectoCatalogo>> r = repositorio().listar();
        assertTrue(r.esExito());
        assertEquals("Pailón", r.datos().get(0).nombre);
    }

    @Test
    public void servidorApagadoEsSinConexion() throws Exception {
        servidor.shutdown();
        apagado = true;
        Resultado<List<ProyectoCatalogo>> r = repositorio().listar();
        assertTrue(r.esSinConexion());
    }

    @Test
    public void simularMuestraMensajeDeRegla() {
        servidor.enqueue(new MockResponse().setResponseCode(409)
                .setBody("{\"mensaje\":\"El proyecto ya no está en financiamiento.\"}"));
        Resultado<Simulacion> r = repositorio().simular("p1", new SupuestosSimulacion());
        assertEquals(409, r.codigoHttp());
        assertEquals("El proyecto ya no está en financiamiento.", r.mensaje());
    }
}
