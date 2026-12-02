package bo.bovium.app.data.remote;

import java.util.List;
import java.util.Map;

import bo.bovium.app.modelo.Avance;
import bo.bovium.app.modelo.Inversion;
import bo.bovium.app.modelo.Portafolio;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.modelo.ProyectoEnCampo;
import bo.bovium.app.modelo.Simulacion;
import bo.bovium.app.modelo.SupuestosSimulacion;
import bo.bovium.app.modelo.Usuario;
import okhttp3.MultipartBody;
import okhttp3.RequestBody;
import retrofit2.Call;
import retrofit2.http.Body;
import retrofit2.http.GET;
import retrofit2.http.Multipart;
import retrofit2.http.POST;
import retrofit2.http.Part;
import retrofit2.http.PartMap;
import retrofit2.http.Path;

/** Endpoints de `apps/api` que usa la app. Las rutas son relativas a BuildConfig.API_URL. */
public interface ApiBovium {

    // ---- Autenticación (RF-02) ----
    @POST("api/auth/login")
    Call<LoginRespuesta> login(@Body LoginPeticion peticion);

    @GET("api/auth/yo")
    Call<Usuario> yo();

    // ---- Productor en campo (RF-18, RNF-04) ----
    @GET("api/avances/proyectos")
    Call<List<ProyectoEnCampo>> proyectosEnEjecucion();

    /** Multipart: id, fechaMedicion, cabezasVivas, pesoPromedioKg|litrosPorDia, latitud, longitud, observaciones, foto. */
    @Multipart
    @POST("api/avances/{proyectoId}")
    Call<Avance> registrarAvance(@Path("proyectoId") String proyectoId,
                                 @PartMap Map<String, RequestBody> campos,
                                 @Part MultipartBody.Part foto);

    // ---- Inversionista (RF-11, RF-12, RF-26) ----
    @GET("api/catalogo")
    Call<List<ProyectoCatalogo>> catalogo();

    @GET("api/catalogo/{id}")
    Call<ProyectoCatalogo> proyectoCatalogo(@Path("id") String id);

    @POST("api/catalogo/{id}/simulacion")
    Call<Simulacion> simular(@Path("id") String id, @Body SupuestosSimulacion supuestos);

    @GET("api/inversiones")
    Call<List<Inversion>> inversiones();

    @GET("api/portafolio")
    Call<Portafolio> portafolio();
}
