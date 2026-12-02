package bo.bovium.app.data.remote;

import java.io.IOException;

import bo.bovium.app.core.ProveedorToken;
import okhttp3.Interceptor;
import okhttp3.Request;
import okhttp3.Response;

/** Agrega `Authorization: Bearer` a cada pedido cuando hay sesión. */
public final class InterceptorToken implements Interceptor {

    private final ProveedorToken proveedor;

    public InterceptorToken(ProveedorToken proveedor) {
        this.proveedor = proveedor;
    }

    @Override
    public Response intercept(Chain cadena) throws IOException {
        Request original = cadena.request();
        String token = proveedor.token();
        if (token == null) return cadena.proceed(original);
        Request conToken = original.newBuilder()
                .header("Authorization", "Bearer " + token)
                .build();
        return cadena.proceed(conToken);
    }
}
