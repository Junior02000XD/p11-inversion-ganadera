package bo.bovium.app.data.repository;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.modelo.Usuario;

/** Inicio de sesión (RF-02). Métodos bloqueantes: llamarlos desde un hilo de fondo. */
public interface AuthRepositorio {

    /**
     * Inicia sesión y guarda el token. Si falla, el mensaje ya viene listo para mostrar:
     * intentos restantes (401), hora de desbloqueo (423) o correo sin confirmar (403).
     */
    Resultado<Usuario> iniciarSesion(String correo, String contrasena);

    void cerrarSesion();

    /** Usuario con sesión vigente, o null. */
    Usuario usuarioActual();
}
