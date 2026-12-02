package bo.bovium.app.ui.login;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.R;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.Usuario;

/** Inicio de sesión: pasa el resultado del repositorio a la pantalla. */
public class LoginViewModel extends AndroidViewModel {

    /** Estado de la pantalla de login. */
    public static final class EstadoLogin {
        public final boolean cargando;
        public final String error;
        public final Usuario usuario;

        EstadoLogin(boolean cargando, String error, Usuario usuario) {
            this.cargando = cargando;
            this.error = error;
            this.usuario = usuario;
        }
    }

    private final Contenedor contenedor;
    private final MutableLiveData<EstadoLogin> estado =
            new MutableLiveData<>(new EstadoLogin(false, null, null));

    public LoginViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
    }

    public LiveData<EstadoLogin> estado() {
        return estado;
    }

    /** Ignora el pedido si ya hay uno en curso. */
    public void iniciarSesion(String correo, String contrasena) {
        EstadoLogin actual = estado.getValue();
        if (actual != null && actual.cargando) return;
        estado.setValue(new EstadoLogin(true, null, null));
        contenedor.ejecutor().execute(() -> {
            EstadoLogin nuevo;
            try {
                Resultado<Usuario> r = contenedor.auth().iniciarSesion(correo, contrasena);
                if (r.esExito()) {
                    nuevo = new EstadoLogin(false, null, r.datos());
                } else {
                    String mensaje = r.mensaje() != null
                            ? r.mensaje()
                            : getApplication().getString(R.string.login_error_generico);
                    nuevo = new EstadoLogin(false, mensaje, null);
                }
            } catch (RuntimeException e) {
                nuevo = new EstadoLogin(false,
                        getApplication().getString(R.string.login_error_generico), null);
            }
            estado.postValue(nuevo);
        });
    }
}
