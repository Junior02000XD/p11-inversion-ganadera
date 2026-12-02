package bo.bovium.app.data.repository;

import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertTrue;

import org.junit.Test;

import java.time.ZoneId;

import bo.bovium.app.modelo.Usuario;

/** Mensajes de error del login y filtro de roles. */
public class AuthRepositorioImplTest {

    private static final ZoneId LA_PAZ = ZoneId.of("America/La_Paz");

    @Test
    public void muestraIntentosRestantes() {
        String json = "{\"mensaje\":\"Correo o contraseña incorrectos.\",\"intentosRestantes\":2}";
        String msg = AuthRepositorioImpl.mensajeLogin(401, json, LA_PAZ);
        assertTrue(msg, msg.contains("Te quedan 2 intentos."));
    }

    @Test
    public void unSoloIntentoEnSingular() {
        String json = "{\"mensaje\":\"Correo o contraseña incorrectos.\",\"intentosRestantes\":1}";
        String msg = AuthRepositorioImpl.mensajeLogin(401, json, LA_PAZ);
        assertTrue(msg, msg.contains("Te queda 1 intento."));
    }

    @Test
    public void bloqueoMuestraHoraLocal() {
        String json = "{\"mensaje\":\"Cuenta bloqueada.\",\"bloqueadoHasta\":\"2026-12-02T15:30:00+00:00\"}";
        String msg = AuthRepositorioImpl.mensajeLogin(423, json, LA_PAZ);
        assertTrue(msg, msg.contains("11:30"));
    }

    @Test
    public void correoSinConfirmarPideConfirmarDesdeWeb() {
        String json = "{\"mensaje\":\"Confirmá tu correo para entrar.\",\"requiereOtp\":true}";
        String msg = AuthRepositorioImpl.mensajeLogin(403, json, LA_PAZ);
        assertTrue(msg, msg.contains("Confirmá tu correo"));
    }

    @Test
    public void cuerpoNoJsonUsaMensajeBase() {
        String msg = AuthRepositorioImpl.mensajeLogin(500, "<html>", LA_PAZ);
        assertTrue(msg.contains("500"));
    }

    @Test
    public void soloProductorEInversionistaPuedenEntrar() {
        Usuario productor = new Usuario();
        productor.rol = Usuario.PRODUCTOR;
        Usuario inversionista = new Usuario();
        inversionista.rol = Usuario.INVERSIONISTA;
        Usuario analista = new Usuario();
        analista.rol = "Analista";
        assertTrue(AuthRepositorioImpl.rolPermitido(productor));
        assertTrue(AuthRepositorioImpl.rolPermitido(inversionista));
        assertFalse(AuthRepositorioImpl.rolPermitido(analista));
        assertFalse(AuthRepositorioImpl.rolPermitido(null));
    }
}
