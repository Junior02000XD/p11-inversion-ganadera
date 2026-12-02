package bo.bovium.app.core;

/** Lo que la capa de red necesita de la sesión. Separado de {@link Sesion} para probarlo sin Android. */
public interface ProveedorToken {
    /** Token JWT vigente o null. */
    String token();

    /** La API respondió 401 a un pedido autenticado: el token venció. */
    void sesionVencida();
}
