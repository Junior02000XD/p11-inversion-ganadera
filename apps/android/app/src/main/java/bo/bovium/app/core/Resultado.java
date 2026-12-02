package bo.bovium.app.core;

import java.util.Collections;
import java.util.List;
import java.util.Map;

/**
 * Respuesta de un repositorio: éxito con datos, error de la API o sin conexión.
 * La UI nunca ve excepciones de red ni códigos de Retrofit.
 */
public final class Resultado<T> {

    public enum Tipo { EXITO, ERROR, SIN_CONEXION }

    private final Tipo tipo;
    private final T datos;
    private final int codigoHttp;
    private final String mensaje;
    private final Map<String, List<String>> erroresPorCampo;

    private Resultado(Tipo tipo, T datos, int codigoHttp, String mensaje, Map<String, List<String>> errores) {
        this.tipo = tipo;
        this.datos = datos;
        this.codigoHttp = codigoHttp;
        this.mensaje = mensaje;
        this.erroresPorCampo = errores == null ? Collections.emptyMap() : errores;
    }

    public static <T> Resultado<T> exito(T datos) {
        return new Resultado<>(Tipo.EXITO, datos, 200, null, null);
    }

    public static <T> Resultado<T> error(int codigoHttp, String mensaje, Map<String, List<String>> errores) {
        return new Resultado<>(Tipo.ERROR, null, codigoHttp, mensaje, errores);
    }

    public static <T> Resultado<T> sinConexion() {
        return new Resultado<>(Tipo.SIN_CONEXION, null, 0,
                "Sin conexión con el servidor. Probá de nuevo cuando tengas señal.", null);
    }

    /** El mismo error, con otro tipo de datos. */
    public <R> Resultado<R> comoError() {
        return new Resultado<>(tipo, null, codigoHttp, mensaje, erroresPorCampo);
    }

    public Tipo tipo() { return tipo; }
    public boolean esExito() { return tipo == Tipo.EXITO; }
    public boolean esSinConexion() { return tipo == Tipo.SIN_CONEXION; }
    public T datos() { return datos; }
    public int codigoHttp() { return codigoHttp; }
    public String mensaje() { return mensaje; }
    public Map<String, List<String>> erroresPorCampo() { return erroresPorCampo; }
}
