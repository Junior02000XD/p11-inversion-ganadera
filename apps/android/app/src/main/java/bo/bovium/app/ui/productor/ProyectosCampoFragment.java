package bo.bovium.app.ui.productor;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;
import androidx.navigation.fragment.NavHostFragment;
import androidx.recyclerview.widget.LinearLayoutManager;

import java.util.List;

import bo.bovium.app.R;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.databinding.FragmentProyectosCampoBinding;
import bo.bovium.app.modelo.ProyectoEnCampo;
import bo.bovium.app.ui.Argumentos;

/** Pantalla «Mis proyectos»: los proyectos en ejecución del productor (RF-18). */
public class ProyectosCampoFragment extends Fragment {

    private FragmentProyectosCampoBinding binding;
    private ProyectosCampoViewModel vm;
    private ProyectosCampoAdapter adapter;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor, @Nullable Bundle estado) {
        binding = FragmentProyectosCampoBinding.inflate(inflater, contenedor, false);
        return binding.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estado) {
        super.onViewCreated(vista, estado);
        vm = new ViewModelProvider(this).get(ProyectosCampoViewModel.class);

        adapter = new ProyectosCampoAdapter(this::registrarAvance);
        binding.lista.setLayoutManager(new LinearLayoutManager(requireContext()));
        binding.lista.setAdapter(adapter);

        binding.refrescar.setOnRefreshListener(vm::cargar);
        binding.reintentar.setOnClickListener(v -> vm.cargar());

        vm.cargando().observe(getViewLifecycleOwner(), binding.refrescar::setRefreshing);
        vm.resultado().observe(getViewLifecycleOwner(), this::mostrar);
    }

    private void mostrar(Resultado<List<ProyectoEnCampo>> resultado) {
        if (resultado == null) return;

        if (resultado.esExito()) {
            List<ProyectoEnCampo> proyectos = resultado.datos();
            adapter.submitList(proyectos);
            if (proyectos == null || proyectos.isEmpty()) {
                mostrarEstado(getString(R.string.vacio_proyectos), false);
            } else {
                binding.estado.setVisibility(View.GONE);
            }
        } else {
            mostrarEstado(resultado.mensaje(), true);
        }
    }

    private void mostrarEstado(String mensaje, boolean conReintentar) {
        binding.mensajeEstado.setText(mensaje);
        binding.reintentar.setVisibility(conReintentar ? View.VISIBLE : View.GONE);
        binding.estado.setVisibility(View.VISIBLE);
    }

    private void registrarAvance(ProyectoEnCampo proyecto) {
        Bundle argumentos = new Bundle();
        argumentos.putString(Argumentos.PROYECTO_ID, proyecto.id);
        argumentos.putString(Argumentos.PROYECTO_NOMBRE, proyecto.nombre);
        argumentos.putString(Argumentos.LINEA, proyecto.linea);
        NavHostFragment.findNavController(this).navigate(R.id.accion_registrar_avance, argumentos);
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        binding = null;
    }
}
