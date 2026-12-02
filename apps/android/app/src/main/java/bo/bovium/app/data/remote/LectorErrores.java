package bo.bovium.app.data.remote;

import com.google.gson.JsonArray;
import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;

import java.io.IOException;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.ArrayList;

import bo.bovium.app.core.Resultado;
import okhttp3.ResponseBody;
import retrofit2.Call;
import retrofit2.Response;

/**
 * Adapter entre Retrofit y {@link Resultado}. Lee los tres formatos de error de la API:
 * {@code {mensaje}} (reglas, 404/409), {@code ValidationProblemDetails} (400) y {@code LoginFallido}.
 */
public final class LectorErrores {

    private LectorErrores() { }

    /** Ejecuta el pedido de forma bloqueante (llamar fuera del hilo principal). */
    public static <T> Resultado<T> ejecutar(Call<T> llamada) {
        try {
            Response<T> r = llamada.execute();
            if (r.isSuccessful()) return Resultado.exito(r.body());
            return leer(r.code(), r.errorBody());
        } catch (IOException e) {
            return Resultado.sinConexion();
        }
    }

    public static <T> Resultado<T> leer(int codigo, ResponseBody cuerpo) {
        String texto = null;
        try {
            texto = cuerpo == null ? null : cuerpo.string();
        } catch (IOException ignorado) {
            // sin cuerpo legible
        }
        return leer(codigo, texto);
    }

    public static <T> Resultado<T> leer(int codigo, String json) {
        Map<String, List<String>> errores = new LinkedHashMap<>();
        String mensaje = null;
        try {
            if (json != null && !json.isBlank()) {
                JsonObject o = JsonParser.parseString(json).getAsJsonObject();
                if (o.has("mensaje") && !o.get("mensaje").isJsonNull()) {
                    mensaje = o.get("mensaje").getAsString();
                }
                if (o.has("errors") && o.get("errors").isJsonObject()) {
                    for (Map.Entry<String, JsonElement> e : o.getAsJsonObject("errors").entrySet()) {
                        List<String> lista = new ArrayList<>();
                        if (e.getValue().isJsonArray()) {
                            JsonArray arr = e.getValue().getAsJsonArray();
                            for (JsonElement m : arr) lista.add(m.getAsString());
                        } else {
                            lista.add(e.getValue().getAsString());
                        }
                        errores.put(minusculaInicial(e.getKey()), lista);
                    }
                    if (mensaje == null && !errores.isEmpty()) {
                        mensaje = errores.values().iterator().next().get(0);
                    }
                }
                if (mensaje == null && o.has("title") && !o.get("title").isJsonNull()) {
                    mensaje = o.get("title").getAsString();
                }
            }
        } catch (RuntimeException ignorado) {
            // cuerpo que no es JSON
        }
        if (mensaje == null) mensaje = porDefecto(codigo);
        return Resultado.error(codigo, mensaje, errores);
    }

    private static String minusculaInicial(String campo) {
        if (campo == null || campo.isEmpty()) return campo;
        return Character.toLowerCase(campo.charAt(0)) + campo.substring(1);
    }

    private static String porDefecto(int codigo) {
        switch (codigo) {
            case 401: return "Tu sesión venció. Volvé a iniciar sesión.";
            case 403: return "No tenés permiso para esta acción.";
            case 404: return "No se encontró lo que buscabas.";
            default: return "El servidor respondió con un error (" + codigo + ").";
        }
    }
}
