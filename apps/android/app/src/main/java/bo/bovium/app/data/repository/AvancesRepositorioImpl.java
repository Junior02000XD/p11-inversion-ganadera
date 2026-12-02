package bo.bovium.app.data.repository;

import androidx.lifecycle.LiveData;
import androidx.lifecycle.Transformations;

import java.io.File;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.math.BigDecimal;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.nio.file.StandardCopyOption;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;
import java.util.function.Supplier;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.data.local.AvancePendiente;
import bo.bovium.app.data.local.AvancePendienteDao;
import bo.bovium.app.data.local.ProyectoCache;
import bo.bovium.app.data.local.ProyectoCacheDao;
import bo.bovium.app.data.remote.ApiBovium;
import bo.bovium.app.data.remote.LectorErrores;
import bo.bovium.app.modelo.Avance;
import bo.bovium.app.modelo.AvanceEnCola;
import bo.bovium.app.modelo.NuevoAvance;
import bo.bovium.app.modelo.ProyectoEnCampo;
import bo.bovium.app.sync.ProgramadorEnvio;
import okhttp3.MediaType;
import okhttp3.MultipartBody;
import okhttp3.RequestBody;
import retrofit2.Response;

/** Cola de avances en el celular y copia de proyectos. Los métodos de red son bloqueantes. */
public class AvancesRepositorioImpl implements AvancesRepositorio {

    private static final MediaType TEXTO = MediaType.parse("text/plain");
    private static final MediaType JPEG = MediaType.parse("image/jpeg");

    private final ApiBovium api;
    private final AvancePendienteDao avancesDao;
    private final ProyectoCacheDao proyectosDao;
    private final File carpetaFotos;
    private final ProgramadorEnvio programador;
    private final Supplier<String> usuarioId;

    public AvancesRepositorioImpl(ApiBovium api, AvancePendienteDao avancesDao, ProyectoCacheDao proyectosDao,
                                  File carpetaFotos, ProgramadorEnvio programador, Supplier<String> usuarioId) {
        this.api = api;
        this.avancesDao = avancesDao;
        this.proyectosDao = proyectosDao;
        this.carpetaFotos = carpetaFotos;
        this.programador = programador;
        this.usuarioId = usuarioId;
    }

    @Override
    public Resultado<List<ProyectoEnCampo>> proyectos() {
        Resultado<List<ProyectoEnCampo>> r = LectorErrores.ejecutar(api.proyectosEnEjecucion());
        String uid = usuarioId.get();
        if (r.esExito()) {
            List<ProyectoEnCampo> lista = r.datos() == null ? new ArrayList<>() : r.datos();
            if (uid != null) proyectosDao.reemplazar(uid, aCache(uid, lista));
            return Resultado.exito(lista);
        }
        if (r.esSinConexion()) {
            List<ProyectoEnCampo> cache = uid == null ? new ArrayList<>() : desCache(proyectosDao.deUsuario(uid));
            return Resultado.exito(cache);
        }
        return r;
    }

    @Override
    public String encolar(NuevoAvance avance) {
        String uid = usuarioId.get();
        if (uid == null) throw new IllegalStateException("No hay sesión para guardar el avance.");
        String id = UUID.randomUUID().toString();
        File destino = fotoDe(id);
        try {
            carpetaFotos.mkdirs();
            Files.copy(Paths.get(avance.rutaFoto), destino.toPath(), StandardCopyOption.REPLACE_EXISTING);
        } catch (IOException e) {
            throw new UncheckedIOException("No se pudo guardar la foto del avance.", e);
        }

        AvancePendiente fila = new AvancePendiente();
        fila.id = id;
        fila.usuarioId = uid;
        fila.proyectoId = avance.proyectoId;
        fila.proyectoNombre = avance.proyectoNombre;
        fila.linea = avance.linea;
        fila.fechaMedicion = avance.fechaMedicion;
        fila.cabezasVivas = avance.cabezasVivas;
        fila.pesoPromedioKg = avance.pesoPromedioKg;
        fila.litrosPorDia = avance.litrosPorDia;
        fila.latitud = avance.latitud;
        fila.longitud = avance.longitud;
        fila.observaciones = avance.observaciones;
        fila.rutaFoto = destino.getAbsolutePath();
        fila.estado = AvanceEnCola.PENDIENTE;
        fila.creadoEn = System.currentTimeMillis();
        avancesDao.guardar(fila);

        programador.programar();
        return id;
    }

    @Override
    public LiveData<List<AvanceEnCola>> cola() {
        return Transformations.map(avancesDao.observarTodos(usuarioId.get()), filas -> {
            List<AvanceEnCola> lista = new ArrayList<>();
            for (AvancePendiente f : filas) lista.add(aCola(f));
            return lista;
        });
    }

    @Override
    public ResumenEnvio enviarPendientes() {
        ResumenEnvio resumen = new ResumenEnvio();
        String uid = usuarioId.get();
        if (uid == null) {
            resumen.requiereSesion = true;
            return resumen;
        }

        for (AvancePendiente a : avancesDao.pendientes(uid)) {
            File foto = fotoDe(a.id);
            if (!foto.exists()) {
                marcarRechazado(a, "Falta la foto del avance.");
                resumen.rechazados++;
                continue;
            }
            try {
                Response<Avance> respuesta = api.registrarAvance(a.proyectoId, camposDe(a), fotoPart(a, foto)).execute();
                if (respuesta.isSuccessful()) {
                    Avance servidor = respuesta.body();
                    a.estado = AvanceEnCola.ENVIADO;
                    a.estadoServidor = servidor == null ? null : servidor.estado;
                    a.mensaje = servidor == null ? null : servidor.motivoObservacion;
                    avancesDao.guardar(a);
                    foto.delete(); // la API ya tiene la foto: se libera el espacio
                    resumen.enviados++;
                } else if (respuesta.code() == 401) {
                    resumen.requiereSesion = true;
                    break;
                } else if (respuesta.code() >= 500) {
                    // Falla del servidor, no del avance: queda pendiente y el Worker reintenta.
                    resumen.sinConexion = true;
                    break;
                } else {
                    Resultado<Avance> error = LectorErrores.leer(respuesta.code(), respuesta.errorBody());
                    marcarRechazado(a, error.mensaje());
                    resumen.rechazados++;
                }
            } catch (IOException sinRed) {
                resumen.sinConexion = true;
                break;
            }
        }

        resumen.pendientes = avancesDao.pendientes(uid).size();
        return resumen;
    }

    @Override
    public void descartar(String id) {
        avancesDao.borrar(id);
        File foto = fotoDe(id);
        if (foto.exists()) foto.delete();
    }

    /** Campos de texto de la petición multipart. Los decimales van con punto. */
    static Map<String, RequestBody> camposDe(AvancePendiente a) {
        Map<String, RequestBody> campos = new LinkedHashMap<>();
        campos.put("id", texto(a.id));
        campos.put("fechaMedicion", texto(a.fechaMedicion));
        campos.put("cabezasVivas", texto(String.valueOf(a.cabezasVivas)));
        if (a.pesoPromedioKg != null) campos.put("pesoPromedioKg", texto(decimal(a.pesoPromedioKg)));
        if (a.litrosPorDia != null) campos.put("litrosPorDia", texto(decimal(a.litrosPorDia)));
        campos.put("latitud", texto(decimal(a.latitud)));
        campos.put("longitud", texto(decimal(a.longitud)));
        if (a.observaciones != null && !a.observaciones.isBlank()) {
            campos.put("observaciones", texto(a.observaciones));
        }
        return campos;
    }

    private MultipartBody.Part fotoPart(AvancePendiente a, File foto) {
        RequestBody cuerpo = RequestBody.create(foto, JPEG);
        return MultipartBody.Part.createFormData("foto", a.id + ".jpg", cuerpo);
    }

    private void marcarRechazado(AvancePendiente a, String mensaje) {
        a.estado = AvanceEnCola.RECHAZADO;
        a.mensaje = mensaje;
        avancesDao.guardar(a);
    }

    private File fotoDe(String id) {
        return new File(carpetaFotos, id + ".jpg");
    }

    private static RequestBody texto(String valor) {
        return RequestBody.create(valor, TEXTO);
    }

    private static String decimal(double valor) {
        return BigDecimal.valueOf(valor).toPlainString();
    }

    private static AvanceEnCola aCola(AvancePendiente f) {
        AvanceEnCola c = new AvanceEnCola();
        c.id = f.id;
        c.proyectoId = f.proyectoId;
        c.proyectoNombre = f.proyectoNombre;
        c.fechaMedicion = f.fechaMedicion;
        c.estado = f.estado;
        c.estadoServidor = f.estadoServidor;
        c.mensaje = f.mensaje;
        return c;
    }

    private static List<ProyectoCache> aCache(String uid, List<ProyectoEnCampo> lista) {
        List<ProyectoCache> filas = new ArrayList<>();
        for (ProyectoEnCampo p : lista) {
            ProyectoCache c = new ProyectoCache();
            c.usuarioId = uid;
            c.id = p.id;
            c.nombre = p.nombre;
            c.linea = p.linea;
            c.ubicacion = p.ubicacion;
            c.estado = p.estado;
            filas.add(c);
        }
        return filas;
    }

    private static List<ProyectoEnCampo> desCache(List<ProyectoCache> filas) {
        List<ProyectoEnCampo> lista = new ArrayList<>();
        for (ProyectoCache c : filas) {
            ProyectoEnCampo p = new ProyectoEnCampo();
            p.id = c.id;
            p.nombre = c.nombre;
            p.linea = c.linea;
            p.ubicacion = c.ubicacion;
            p.estado = c.estado;
            lista.add(p);
        }
        return lista;
    }
}
