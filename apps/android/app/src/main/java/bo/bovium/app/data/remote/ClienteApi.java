package bo.bovium.app.data.remote;

import java.util.concurrent.TimeUnit;

import bo.bovium.app.BuildConfig;
import bo.bovium.app.core.ProveedorToken;
import okhttp3.OkHttpClient;
import okhttp3.logging.HttpLoggingInterceptor;
import retrofit2.Retrofit;
import retrofit2.converter.gson.GsonConverterFactory;

/** Arma Retrofit + OkHttp con los interceptores de token y sesión vencida. */
public final class ClienteApi {
    private ClienteApi() { }

    public static ApiBovium crear(String urlBase, ProveedorToken proveedor) {
        OkHttpClient.Builder builder = new OkHttpClient.Builder()
                .connectTimeout(10, TimeUnit.SECONDS)
                .readTimeout(30, TimeUnit.SECONDS)
                .writeTimeout(60, TimeUnit.SECONDS)
                .addInterceptor(new InterceptorToken(proveedor))
                .addInterceptor(new InterceptorSesionVencida(proveedor));
        if (BuildConfig.DEBUG) {
            HttpLoggingInterceptor registro = new HttpLoggingInterceptor();
            registro.setLevel(HttpLoggingInterceptor.Level.BASIC);
            builder.addInterceptor(registro);
        }
        return new Retrofit.Builder()
                .baseUrl(urlBase)
                .client(builder.build())
                .addConverterFactory(GsonConverterFactory.create())
                .build()
                .create(ApiBovium.class);
    }
}
