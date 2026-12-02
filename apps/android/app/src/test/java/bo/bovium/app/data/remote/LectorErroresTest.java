package bo.bovium.app.data.remote;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertTrue;

import org.junit.Test;

import bo.bovium.app.core.Resultado;

/** Lectura de los formatos de error de la API. */
public class LectorErroresTest {

    @Test
    public void mensajeDeReglaNegocio() {
        Resultado<Object> r = LectorErrores.leer(409, "{\"mensaje\":\"x\"}");
        assertEquals("x", r.mensaje());
        assertEquals(409, r.codigoHttp());
    }

    @Test
    public void validationProblemDetailsDejaErrorPorCampo() {
        String json = "{\"title\":\"One or more validation errors occurred.\","
                + "\"errors\":{\"CabezasVivas\":[\"Indica las cabezas.\"]}}";
        Resultado<Object> r = LectorErrores.leer(400, json);
        assertEquals("Indica las cabezas.", r.mensaje());
        assertTrue(r.erroresPorCampo().containsKey("cabezasVivas"));
        assertEquals("Indica las cabezas.", r.erroresPorCampo().get("cabezasVivas").get(0));
    }

    @Test
    public void cuerpoNoJsonUsaMensajePorDefecto() {
        Resultado<Object> r = LectorErrores.leer(500, "<html>error</html>");
        assertTrue(r.mensaje().contains("500"));
    }

    @Test
    public void cuerpoVacioEn404UsaMensajeDeNoEncontrado() {
        Resultado<Object> r = LectorErrores.leer(404, (String) null);
        assertEquals("No se encontró lo que buscabas.", r.mensaje());
    }
}
