package bo.bovium.app.core;

import android.content.Context;
import android.content.SharedPreferences;

import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import com.google.gson.Gson;

import java.time.OffsetDateTime;

import bo.bovium.app.modelo.Usuario;

/**
 * Sesión del usuario: token JWT (vence a los 120 min, sin refresco) y datos del usuario.
 * Vive en SharedPreferences privadas de la app.
 */
public class Sesion implements ProveedorToken {

    private static final String ARCHIVO = "p11.sesion";
    private static final String TOKEN = "token";
    private static final String EXPIRA = "fechaExpiracion";
    private static final String USUARIO = "usuario";

    private final SharedPreferences prefs;
    private final Gson gson = new Gson();
    private final MutableLiveData<Usuario> usuario = new MutableLiveData<>();
    private final MutableLiveData<Boolean> vencida = new MutableLiveData<>(false);

    public Sesion(Context contexto) {
        prefs = contexto.getSharedPreferences(ARCHIVO, Context.MODE_PRIVATE);
        usuario.setValue(activa() ? usuario() : null);
    }

    public void guardar(String token, String fechaExpiracion, Usuario u) {
        prefs.edit()
                .putString(TOKEN, token)
                .putString(EXPIRA, fechaExpiracion)
                .putString(USUARIO, gson.toJson(u))
                .apply();
        vencida.postValue(false);
        usuario.postValue(u);
    }

    @Override
    public String token() {
        return activa() ? prefs.getString(TOKEN, null) : null;
    }

    public Usuario usuario() {
        String json = prefs.getString(USUARIO, null);
        return json == null ? null : gson.fromJson(json, Usuario.class);
    }

    /** Hay token y no venció. */
    public boolean activa() {
        String token = prefs.getString(TOKEN, null);
        String expira = prefs.getString(EXPIRA, null);
        if (token == null || expira == null) return false;
        try {
            return OffsetDateTime.parse(expira).isAfter(OffsetDateTime.now());
        } catch (RuntimeException e) {
            return false;
        }
    }

    public void cerrar() {
        prefs.edit().clear().apply();
        usuario.postValue(null);
    }

    @Override
    public void sesionVencida() {
        cerrar();
        vencida.postValue(true);
    }

    /** El aviso de sesión vencida ya se mostró: no repetirlo al rotar la pantalla. */
    public void avisoVencidaMostrado() {
        vencida.setValue(false);
    }

    /** Usuario con sesión, o null al cerrarla. */
    public LiveData<Usuario> observarUsuario() { return usuario; }

    /** true cuando la sesión se cerró sola por un 401 (para avisar «volvé a iniciar sesión»). */
    public LiveData<Boolean> observarVencida() { return vencida; }
}
