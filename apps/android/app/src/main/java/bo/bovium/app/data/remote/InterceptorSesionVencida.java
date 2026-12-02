package bo.bovium.app.data.remote;

import java.io.IOException;

import bo.bovium.app.core.ProveedorToken;
import okhttp3.Interceptor;
import okhttp3.Request;
import okhttp3.Response;

/** Avisa al proveedor cuando un pedido autenticado recibe 401 (la sesión venció). */
public final class InterceptorSesionVencida implements Interceptor {

    private final ProveedorToken proveedor;

    public InterceptorSesionVencida(ProveedorToken proveedor) {
        this.proveedor = proveedor;
    }

    @Override
    public Response intercept(Chain cadena) throws IOException {
        Request pedido = cadena.request();
        Response respuesta = cadena.proceed(pedido);
        // Los 401 de /api/auth/ son credenciales incorrectas, no una sesión vencida.
        if (respuesta.code() == 401 && !pedido.url().encodedPath().contains("/api/auth/")) {
            proveedor.sesionVencida();
        }
        return respuesta;
    }
}
