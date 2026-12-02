package bo.bovium.app.ui.inversor;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;
import androidx.navigation.Navigation;

import java.util.List;

import bo.bovium.app.R;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.databinding.FragmentCatalogoBinding;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.ui.Argumentos;

/** Catálogo de proyectos abiertos a inversión (RF-11). */
public class CatalogoFragment extends Fragment {

    private FragmentCatalogoBinding b;
    private CatalogoViewModel vm;
    private CatalogoAdapter adaptador;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor, @Nullable Bundle estado) {
        b = FragmentCatalogoBinding.inflate(inflater, contenedor, false);
        return b.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estado) {
        super.onViewCreated(vista, estado);
        vm = new ViewModelProvider(this).get(CatalogoViewModel.class);

        adaptador = new CatalogoAdapter(this::abrirDetalle);
        b.lista.setAdapter(adaptador);

        b.swipe.setOnRefreshListener(vm::cargar);
        b.botonReintentar.setOnClickListener(v -> vm.cargar());

        vm.cargando().observe(getViewLifecycleOwner(), cargando -> b.swipe.setRefreshing(Boolean.TRUE.equals(cargando)));
        vm.resultado().observe(getViewLifecycleOwner(), this::mostrar);
        vm.cargarSiFalta();
    }

    private void mostrar(Resultado<List<ProyectoCatalogo>> r) {
        if (r == null) return;
        if (r.esExito()) {
            List<ProyectoCatalogo> proyectos = r.datos();
            adaptador.reemplazar(proyectos);
            if (proyectos == null || proyectos.isEmpty()) {
                mostrarEstado(getString(R.string.catalogo_vacio), false);
            } else {
                b.panelEstado.setVisibility(View.GONE);
            }
        } else {
            adaptador.reemplazar(null);
            String mensaje = r.mensaje() != null ? r.mensaje() : getString(R.string.error_cargar);
            mostrarEstado(mensaje, true);
        }
    }

    private void mostrarEstado(String texto, boolean conReintentar) {
        b.textoEstado.setText(texto);
        b.botonReintentar.setVisibility(conReintentar ? View.VISIBLE : View.GONE);
        b.panelEstado.setVisibility(View.VISIBLE);
    }

    private void abrirDetalle(ProyectoCatalogo proyecto) {
        Bundle args = new Bundle();
        args.putString(Argumentos.PROYECTO_ID, proyecto.id);
        Navigation.findNavController(b.getRoot()).navigate(R.id.accion_detalle, args);
    }

    @Override
    public void onDestroyView() {
        b = null;
        super.onDestroyView();
    }
}
