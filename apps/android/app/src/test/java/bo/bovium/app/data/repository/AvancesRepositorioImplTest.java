package bo.bovium.app.data.repository;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertNotNull;
import static org.junit.Assert.assertTrue;

import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import org.junit.After;
import org.junit.Before;
import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.data.local.AvancePendiente;
import bo.bovium.app.data.local.AvancePendienteDao;
import bo.bovium.app.data.local.ProyectoCache;
import bo.bovium.app.data.local.ProyectoCacheDao;
import bo.bovium.app.data.remote.ApiBovium;
import bo.bovium.app.modelo.AvanceEnCola;
import bo.bovium.app.modelo.NuevoAvance;
import bo.bovium.app.modelo.ProyectoEnCampo;
import bo.bovium.app.sync.ProgramadorEnvio;
import okhttp3.mockwebserver.MockResponse;
import okhttp3.mockwebserver.MockWebServer;
import okhttp3.mockwebserver.RecordedRequest;
import retrofit2.Retrofit;
import retrofit2.converter.gson.GsonConverterFactory;

public class AvancesRepositorioImplTest {

    private static final String USUARIO = "u1";

    @Rule
    public TemporaryFolder carpeta = new TemporaryFolder();

    private MockWebServer servidor;
    private FakeAvancesDao avancesDao;
    private FakeProyectosDao proyectosDao;
    private ContadorProgramador programador;
    private File carpetaFotos;
    private File foto;
    private AvancesRepositorioImpl repo;

    @Before
    public void preparar() throws Exception {
        servidor = new MockWebServer();
        servidor.start();
        ApiBovium api = new Retrofit.Builder()
                .baseUrl(servidor.url("/"))
                .addConverterFactory(GsonConverterFactory.create())
                .build()
                .create(ApiBovium.class);
        avancesDao = new FakeAvancesDao();
        proyectosDao = new FakeProyectosDao();
        programador = new ContadorProgramador();
        carpetaFotos = carpeta.newFolder("avances");
        foto = carpeta.newFile("original.jpg");
        Files.write(foto.toPath(), "jpg-de-prueba".getBytes(StandardCharsets.UTF_8));
        repo = new AvancesRepositorioImpl(api, avancesDao, proyectosDao, carpetaFotos, programador, () -> USUARIO);
    }

    @After
    public void cerrar() throws Exception {
        servidor.shutdown();
    }

    @Test
    public void encolarGuardaPendienteCopiaLaFotoYProgramaUnaVez() {
        String id = repo.encolar(engorde());

        AvancePendiente fila = avancesDao.buscar(id);
        assertNotNull(fila);
        assertEquals(AvanceEnCola.PENDIENTE, fila.estado);
        assertEquals(USUARIO, fila.usuarioId);
        assertTrue(new File(carpetaFotos, id + ".jpg").exists());
        assertTrue(foto.exists());
        assertEquals(1, programador.llamadas);
    }

    @Test
    public void respuesta201MarcaEnviadoYBorraLaFoto() throws Exception {
        servidor.enqueue(new MockResponse().setResponseCode(201).setBody(
                "{\"id\":\"x\",\"estado\":\"Aceptado\",\"motivoObservacion\":null}"));
        String id = repo.encolar(engorde());

        AvancesRepositorio.ResumenEnvio resumen = repo.enviarPendientes();

        assertEquals(1, resumen.enviados);
        assertEquals(0, resumen.pendientes);
        AvancePendiente fila = avancesDao.buscar(id);
        assertEquals(AvanceEnCola.ENVIADO, fila.estado);
        assertEquals("Aceptado", fila.estadoServidor);
        assertFalse(new File(carpetaFotos, id + ".jpg").exists());
    }

    @Test
    public void peticionVaAlProyectoConIdYPesoConPunto() throws Exception {
        servidor.enqueue(new MockResponse().setResponseCode(201).setBody(
                "{\"id\":\"x\",\"estado\":\"Aceptado\"}"));
        String id = repo.encolar(engorde());

        repo.enviarPendientes();

        RecordedRequest pedido = servidor.takeRequest();
        assertEquals("/api/avances/p1", pedido.getPath());
        String cuerpo = pedido.getBody().readUtf8();
        assertTrue(cuerpo.contains(id));
        assertTrue(cuerpo.contains("412.5"));
    }

    @Test
    public void respuesta200PorIdRepetidoTambienEsEnviado() {
        servidor.enqueue(new MockResponse().setResponseCode(200).setBody(
                "{\"id\":\"x\",\"estado\":\"Observado\",\"motivoObservacion\":\"Peso alto\"}"));
        String id = repo.encolar(engorde());

        AvancesRepositorio.ResumenEnvio resumen = repo.enviarPendientes();

        assertEquals(1, resumen.enviados);
        AvancePendiente fila = avancesDao.buscar(id);
        assertEquals(AvanceEnCola.ENVIADO, fila.estado);
        assertEquals("Peso alto", fila.mensaje);
    }

    @Test
    public void respuesta409MarcaRechazadoConElMensajeDeLaApi() {
        servidor.enqueue(new MockResponse().setResponseCode(409).setBody(
                "{\"mensaje\":\"El proyecto no está en ejecución.\"}"));
        String id = repo.encolar(engorde());

        AvancesRepositorio.ResumenEnvio resumen = repo.enviarPendientes();

        assertEquals(1, resumen.rechazados);
        AvancePendiente fila = avancesDao.buscar(id);
        assertEquals(AvanceEnCola.RECHAZADO, fila.estado);
        assertEquals("El proyecto no está en ejecución.", fila.mensaje);
    }

    @Test
    public void respuesta401DejaPendienteYPideSesion() {
        servidor.enqueue(new MockResponse().setResponseCode(401));
        String id = repo.encolar(engorde());

        AvancesRepositorio.ResumenEnvio resumen = repo.enviarPendientes();

        assertTrue(resumen.requiereSesion);
        assertFalse(resumen.sinConexion);
        assertEquals(AvanceEnCola.PENDIENTE, avancesDao.buscar(id).estado);
    }

    @Test
    public void servidorCaidoDejaPendienteYSinConexion() throws Exception {
        String id = repo.encolar(engorde());
        servidor.shutdown();

        AvancesRepositorio.ResumenEnvio resumen = repo.enviarPendientes();

        assertTrue(resumen.sinConexion);
        assertEquals(AvanceEnCola.PENDIENTE, avancesDao.buscar(id).estado);
    }

    @Test
    public void fotoFaltanteMarcaRechazado() {
        String id = repo.encolar(engorde());
        new File(carpetaFotos, id + ".jpg").delete();

        repo.enviarPendientes();

        AvancePendiente fila = avancesDao.buscar(id);
        assertEquals(AvanceEnCola.RECHAZADO, fila.estado);
        assertEquals("Falta la foto del avance.", fila.mensaje);
    }

    @Test
    public void proyectosSinConexionDevuelveLaUltimaCopia() throws Exception {
        servidor.enqueue(new MockResponse().setResponseCode(200).setBody(
                "[{\"id\":\"p1\",\"nombre\":\"Engorde Norte\",\"linea\":\"Engorde\",\"ubicacion\":\"Warnes\",\"estado\":\"Ejecucion\"}]"));
        Resultado<List<ProyectoEnCampo>> primero = repo.proyectos();
        assertTrue(primero.esExito());
        assertEquals(1, primero.datos().size());

        servidor.shutdown();
        Resultado<List<ProyectoEnCampo>> segundo = repo.proyectos();

        assertTrue(segundo.esExito());
        assertEquals(1, segundo.datos().size());
        assertEquals("Engorde Norte", segundo.datos().get(0).nombre);
    }

    @Test
    public void camposDeLecheriaIncluyeLitrosYNoPeso() {
        AvancePendiente a = new AvancePendiente();
        a.id = "abc";
        a.proyectoId = "p2";
        a.linea = "Lecheria";
        a.fechaMedicion = "2026-12-02T10:15:00-04:00";
        a.cabezasVivas = 12;
        a.litrosPorDia = 18.25;
        a.latitud = -17.5;
        a.longitud = -63.1;

        Map<String, okhttp3.RequestBody> campos = AvancesRepositorioImpl.camposDe(a);

        assertTrue(campos.containsKey("litrosPorDia"));
        assertFalse(campos.containsKey("pesoPromedioKg"));
        assertFalse(campos.containsKey("observaciones"));
    }

    private NuevoAvance engorde() {
        NuevoAvance n = new NuevoAvance();
        n.proyectoId = "p1";
        n.proyectoNombre = "Engorde Norte";
        n.linea = "Engorde";
        n.fechaMedicion = "2026-12-02T10:15:00-04:00";
        n.cabezasVivas = 40;
        n.pesoPromedioKg = 412.5;
        n.latitud = -17.78;
        n.longitud = -63.18;
        n.observaciones = "";
        n.rutaFoto = foto.getAbsolutePath();
        return n;
    }

    /** Cuenta cuántas veces se pidió programar el envío. */
    static final class ContadorProgramador implements ProgramadorEnvio {
        int llamadas;

        @Override
        public void programar() {
            llamadas++;
        }
    }

    /** Cola de avances en memoria. */
    static final class FakeAvancesDao implements AvancePendienteDao {
        private final Map<String, AvancePendiente> filas = new HashMap<>();

        @Override
        public void guardar(AvancePendiente avance) {
            filas.put(avance.id, avance);
        }

        @Override
        public List<AvancePendiente> pendientes(String usuarioId) {
            List<AvancePendiente> lista = new ArrayList<>();
            for (AvancePendiente a : filas.values()) {
                if (usuarioId.equals(a.usuarioId) && AvanceEnCola.PENDIENTE.equals(a.estado)) lista.add(a);
            }
            lista.sort(Comparator.comparingLong(a -> a.creadoEn));
            return lista;
        }

        @Override
        public LiveData<List<AvancePendiente>> observarTodos(String usuarioId) {
            return new MutableLiveData<>();
        }

        @Override
        public AvancePendiente buscar(String id) {
            return filas.get(id);
        }

        @Override
        public void borrar(String id) {
            filas.remove(id);
        }
    }

    /** Copia de proyectos en memoria. */
    static final class FakeProyectosDao implements ProyectoCacheDao {
        private final List<ProyectoCache> filas = new ArrayList<>();

        @Override
        public List<ProyectoCache> deUsuario(String usuarioId) {
            List<ProyectoCache> lista = new ArrayList<>();
            for (ProyectoCache p : filas) {
                if (usuarioId.equals(p.usuarioId)) lista.add(p);
            }
            return lista;
        }

        @Override
        public void guardarTodos(List<ProyectoCache> proyectos) {
            filas.addAll(proyectos);
        }

        @Override
        public void borrarDeUsuario(String usuarioId) {
            filas.removeIf(p -> usuarioId.equals(p.usuarioId));
        }
    }
}
