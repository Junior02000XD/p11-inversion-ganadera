package bo.bovium.app.data.repository;

import com.google.gson.Gson;

import java.io.IOException;
import java.time.OffsetDateTime;
import java.time.ZoneId;
import java.time.format.DateTimeFormatter;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.core.Sesion;
import bo.bovium.app.data.remote.ApiBovium;
import bo.bovium.app.data.remote.LectorErrores;
import bo.bovium.app.data.remote.LoginFallido;
import bo.bovium.app.data.remote.LoginPeticion;
import bo.bovium.app.data.remote.LoginRespuesta;
import bo.bovium.app.modelo.Usuario;
import retrofit2.Response;

/** Inicio de sesión contra la API. Solo deja entrar a productores e inversionistas. */
public class AuthRepositorioImpl implements AuthRepositorio {

    private static final DateTimeFormatter HORA = DateTimeFormatter.ofPattern("HH:mm");
    private static final Gson GSON = new Gson();

    private final ApiBovium api;
    private final Sesion sesion;

    public AuthRepositorioImpl(ApiBovium api, Sesion sesion) {
        this.api = api;
        this.sesion = sesion;
    }

    @Override
    public Resultado<Usuario> iniciarSesion(String correo, String contrasena) {
        if (correo == null || correo.isBlank() || contrasena == null || contrasena.isBlank()) {
            return Resultado.error(400, "Ingresá tu correo y tu contraseña.", null);
        }
        try {
            Response<LoginRespuesta> r = api.login(new LoginPeticion(correo.trim(), contrasena)).execute();
            if (r.isSuccessful() && r.body() != null) {
                LoginRespuesta cuerpo = r.body();
                Usuario usuario = cuerpo.usuario;
                if (!rolPermitido(usuario)) {
                    return Resultado.error(403,
                            "La app es para productores e inversionistas. Analistas y administradores usan la web.",
                            null);
                }
                sesion.guardar(cuerpo.token, cuerpo.fechaExpiracion, usuario);
                return Resultado.exito(usuario);
            }
            String json = r.errorBody() == null ? null : r.errorBody().string();
            Resultado<Usuario> base = LectorErrores.leer(r.code(), json);
            return Resultado.error(r.code(), mensajeLogin(r.code(), json, ZoneId.systemDefault()),
                    base.erroresPorCampo());
        } catch (IOException e) {
            return Resultado.sinConexion();
        }
    }

    @Override
    public void cerrarSesion() {
        sesion.cerrar();
    }

    @Override
    public Usuario usuarioActual() {
        return sesion.activa() ? sesion.usuario() : null;
    }

    /** true si el rol puede usar la app móvil. */
    static boolean rolPermitido(Usuario usuario) {
        return usuario != null
                && (Usuario.PRODUCTOR.equals(usuario.rol) || Usuario.INVERSIONISTA.equals(usuario.rol));
    }

    /** Mensaje listo para mostrar al fallar el login, con intentos, hora de desbloqueo o aviso de OTP. */
    static String mensajeLogin(int codigo, String json, ZoneId zona) {
        String base = LectorErrores.leer(codigo, json).mensaje();
        LoginFallido f = parsear(json);
        if (f == null) return base;
        StringBuilder sb = new StringBuilder(base);
        if (codigo == 401 && f.intentosRestantes != null) {
            int n = f.intentosRestantes;
            sb.append(n == 1 ? " Te queda 1 intento." : " Te quedan " + n + " intentos.");
        }
        if (codigo == 423 && f.bloqueadoHasta != null) {
            try {
                OffsetDateTime hasta = OffsetDateTime.parse(f.bloqueadoHasta);
                sb.append(" Podés volver a intentar a las ")
                        .append(hasta.atZoneSameInstant(zona).format(HORA))
                        .append(".");
            } catch (RuntimeException ignorado) {
                // fecha que no se puede leer: se muestra solo el mensaje base
            }
        }
        if (codigo == 403 && f.requiereOtp) {
            sb.append(" Confirmá tu correo desde la web de Bovium.");
        }
        return sb.toString();
    }

    private static LoginFallido parsear(String json) {
        if (json == null || json.isBlank()) return null;
        try {
            return GSON.fromJson(json, LoginFallido.class);
        } catch (RuntimeException e) {
            return null;
        }
    }
}
