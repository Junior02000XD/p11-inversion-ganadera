package bo.bovium.app.di;

import android.content.Context;

import java.io.File;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

import bo.bovium.app.BuildConfig;
import bo.bovium.app.core.Sesion;
import bo.bovium.app.data.local.BaseLocal;
import bo.bovium.app.data.remote.ApiBovium;
import bo.bovium.app.data.remote.ClienteApi;
import bo.bovium.app.data.repository.AuthRepositorio;
import bo.bovium.app.data.repository.AuthRepositorioImpl;
import bo.bovium.app.data.repository.AvancesRepositorio;
import bo.bovium.app.data.repository.AvancesRepositorioImpl;
import bo.bovium.app.data.repository.CatalogoRepositorio;
import bo.bovium.app.data.repository.CatalogoRepositorioImpl;
import bo.bovium.app.data.repository.InversionesRepositorio;
import bo.bovium.app.data.repository.InversionesRepositorioImpl;
import bo.bovium.app.sync.ProgramadorEnvio;
import bo.bovium.app.sync.ProgramadorSync;

/**
 * Inyección de dependencias manual: arma una sola vez la red, la base local y los repositorios.
 * Es el equivalente de la «configuración inyectada» de la API (en lugar de Singletons sueltos).
 */
public final class Contenedor {

    private final Sesion sesion;
    private final ExecutorService ejecutor = Executors.newFixedThreadPool(2);
    private final AuthRepositorio auth;
    private final AvancesRepositorio avances;
    private final CatalogoRepositorio catalogo;
    private final InversionesRepositorio inversiones;
    private final ProgramadorEnvio programadorEnvio;

    public Contenedor(Context contexto) {
        Context app = contexto.getApplicationContext();
        sesion = new Sesion(app);
        ApiBovium api = ClienteApi.crear(BuildConfig.API_URL, sesion);
        BaseLocal base = BaseLocal.obtener(app);
        programadorEnvio = new ProgramadorSync(app);

        auth = new AuthRepositorioImpl(api, sesion);
        catalogo = new CatalogoRepositorioImpl(api);
        inversiones = new InversionesRepositorioImpl(api);
        avances = new AvancesRepositorioImpl(
                api,
                base.avancesDao(),
                base.proyectosDao(),
                new File(app.getFilesDir(), "avances"),
                programadorEnvio,
                () -> {
                    var u = sesion.usuario();
                    return u == null ? null : u.id;
                });
    }

    public Sesion sesion() { return sesion; }
    public ExecutorService ejecutor() { return ejecutor; }
    public AuthRepositorio auth() { return auth; }
    public AvancesRepositorio avances() { return avances; }
    public CatalogoRepositorio catalogo() { return catalogo; }
    public InversionesRepositorio inversiones() { return inversiones; }
    /** Envía la cola de avances apenas haya red (tras iniciar sesión o con «Enviar ahora»). */
    public ProgramadorEnvio programadorEnvio() { return programadorEnvio; }
}
