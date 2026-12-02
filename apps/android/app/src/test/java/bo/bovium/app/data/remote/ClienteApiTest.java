package bo.bovium.app.data.remote;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertNull;

import org.junit.After;
import org.junit.Before;
import org.junit.Test;

import bo.bovium.app.core.ProveedorToken;
import okhttp3.mockwebserver.MockResponse;
import okhttp3.mockwebserver.MockWebServer;
import okhttp3.mockwebserver.RecordedRequest;

/** Interceptores de token y sesión vencida contra un servidor falso. */
public class ClienteApiTest {

    /** Token fijo que cuenta las sesiones vencidas. */
    private static final class ProveedorFalso implements ProveedorToken {
        final String token;
        int vencidas;

        ProveedorFalso(String token) {
            this.token = token;
        }

        @Override public String token() { return token; }
        @Override public void sesionVencida() { vencidas++; }
    }

    private MockWebServer servidor;

    @Before
    public void arrancar() throws Exception {
        servidor = new MockWebServer();
        servidor.start();
    }

    @After
    public void apagar() throws Exception {
        servidor.shutdown();
    }

    @Test
    public void conTokenAgregaBearer() throws Exception {
        ProveedorFalso proveedor = new ProveedorFalso("abc");
        servidor.enqueue(new MockResponse().setBody("[]"));
        ClienteApi.crear(servidor.url("/").toString(), proveedor).catalogo().execute();
        RecordedRequest pedido = servidor.takeRequest();
        assertEquals("Bearer abc", pedido.getHeader("Authorization"));
    }

    @Test
    public void sinTokenNoAgregaHeader() throws Exception {
        ProveedorFalso proveedor = new ProveedorFalso(null);
        servidor.enqueue(new MockResponse().setBody("[]"));
        ClienteApi.crear(servidor.url("/").toString(), proveedor).catalogo().execute();
        RecordedRequest pedido = servidor.takeRequest();
        assertNull(pedido.getHeader("Authorization"));
    }

    @Test
    public void rutaProtegidaCon401AvisaSesionVencida() throws Exception {
        ProveedorFalso proveedor = new ProveedorFalso("abc");
        servidor.enqueue(new MockResponse().setResponseCode(401));
        ClienteApi.crear(servidor.url("/").toString(), proveedor).catalogo().execute();
        assertEquals(1, proveedor.vencidas);
    }

    @Test
    public void loginCon401NoAvisaSesionVencida() throws Exception {
        ProveedorFalso proveedor = new ProveedorFalso(null);
        servidor.enqueue(new MockResponse().setResponseCode(401).setBody("{\"mensaje\":\"no\"}"));
        ClienteApi.crear(servidor.url("/").toString(), proveedor)
                .login(new LoginPeticion("a@b.bo", "x")).execute();
        assertEquals(0, proveedor.vencidas);
    }
}
