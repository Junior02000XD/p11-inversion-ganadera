package bo.bovium.app.ui;

import android.view.Menu;
import android.view.MenuItem;
import android.view.View;

import androidx.annotation.NonNull;
import androidx.appcompat.app.AppCompatActivity;
import androidx.navigation.NavController;
import androidx.navigation.NavDestination;
import androidx.navigation.NavOptions;
import androidx.navigation.fragment.NavHostFragment;
import androidx.navigation.ui.AppBarConfiguration;
import androidx.navigation.ui.NavigationUI;

import com.google.android.material.snackbar.Snackbar;

import java.util.Set;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.R;
import bo.bovium.app.databinding.ActivityMainBinding;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.Usuario;

/** Única activity: barra superior, navegación inferior por rol y la sesión como guía. */
public class MainActivity extends AppCompatActivity {

    /** Destinos donde la barra inferior no se muestra. */
    private static final Set<Integer> DESTINOS_SIN_BARRA =
            Set.of(R.id.login, R.id.registrarAvance, R.id.detalleProyecto);

    private ActivityMainBinding binding;
    private Contenedor contenedor;
    private NavController nav;
    private AppBarConfiguration appBarConfig;
    private Usuario usuarioActual;
    private boolean navegacionConfigurada;

    @Override
    protected void onCreate(android.os.Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        binding = ActivityMainBinding.inflate(getLayoutInflater());
        setContentView(binding.getRoot());
        setSupportActionBar(binding.barra);

        // Asegura que el NavHostFragment ya esté creado y con su grafo.
        getSupportFragmentManager().executePendingTransactions();
        NavHostFragment host = (NavHostFragment) getSupportFragmentManager()
                .findFragmentById(R.id.nav_host);
        nav = host.getNavController();

        appBarConfig = new AppBarConfiguration.Builder(
                R.id.proyectosCampo, R.id.pendientes, R.id.catalogo, R.id.inversiones, R.id.login)
                .build();
        NavigationUI.setupActionBarWithNavController(this, nav, appBarConfig);
        nav.addOnDestinationChangedListener((controlador, destino, argumentos) ->
                actualizarNavegacion(destino.getId()));

        contenedor = BoviumApp.de(this);
        contenedor.sesion().observarUsuario().observe(this, this::reaccionarSesion);
        contenedor.sesion().observarVencida().observe(this, vencida -> {
            if (Boolean.TRUE.equals(vencida)) {
                Snackbar.make(binding.getRoot(), R.string.sesion_vencida, Snackbar.LENGTH_LONG).show();
                contenedor.sesion().avisoVencidaMostrado();
            }
        });
    }

    private void reaccionarSesion(Usuario u) {
        usuarioActual = u;
        // Sin destino actual todavía, el grafo no está listo: se reacciona en la próxima sesión.
        if (nav.getCurrentDestination() == null) return;

        if (u == null) {
            binding.barra.setTitle(R.string.app_name);
            binding.barra.setSubtitle(null);
            binding.navegacion.getMenu().clear();
            if (destinoActual() != R.id.login) {
                nav.navigate(R.id.login, null,
                        new NavOptions.Builder().setPopUpTo(R.id.nav_graph, true).build());
            }
        } else {
            boolean productor = Usuario.PRODUCTOR.equals(u.rol);
            binding.navegacion.getMenu().clear();
            binding.navegacion.inflateMenu(productor ? R.menu.menu_productor : R.menu.menu_inversor);
            if (!navegacionConfigurada) {
                NavigationUI.setupWithNavController(binding.navegacion, nav);
                navegacionConfigurada = true;
            }
            binding.barra.setSubtitle(u.nombre);
            if (destinoActual() == R.id.login) {
                nav.navigate(productor ? R.id.proyectosCampo : R.id.catalogo, null,
                        new NavOptions.Builder().setPopUpTo(R.id.login, true).build());
            }
            // Envía los avances en cola apenas haya red.
            if (productor) contenedor.programadorEnvio().programar();
        }
        invalidateOptionsMenu();
        actualizarNavegacion(destinoActual());
    }

    private int destinoActual() {
        NavDestination destino = nav.getCurrentDestination();
        return destino == null ? -1 : destino.getId();
    }

    private void actualizarNavegacion(int destinoId) {
        boolean mostrar = usuarioActual != null && !DESTINOS_SIN_BARRA.contains(destinoId);
        binding.navegacion.setVisibility(mostrar ? View.VISIBLE : View.GONE);
    }

    @Override
    public boolean onCreateOptionsMenu(Menu menu) {
        getMenuInflater().inflate(R.menu.menu_barra, menu);
        return true;
    }

    @Override
    public boolean onPrepareOptionsMenu(Menu menu) {
        MenuItem cerrar = menu.findItem(R.id.accion_cerrar_sesion);
        if (cerrar != null) cerrar.setVisible(usuarioActual != null);
        return super.onPrepareOptionsMenu(menu);
    }

    @Override
    public boolean onOptionsItemSelected(@NonNull MenuItem item) {
        if (item.getItemId() == R.id.accion_cerrar_sesion) {
            // Sesion avisa a null y reaccionarSesion lleva al login.
            contenedor.ejecutor().execute(() -> contenedor.auth().cerrarSesion());
            return true;
        }
        return super.onOptionsItemSelected(item);
    }

    @Override
    public boolean onSupportNavigateUp() {
        return NavigationUI.navigateUp(nav, appBarConfig) || super.onSupportNavigateUp();
    }
}
