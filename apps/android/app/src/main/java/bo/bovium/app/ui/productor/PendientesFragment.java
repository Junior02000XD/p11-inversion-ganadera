package bo.bovium.app.ui.productor;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;
import androidx.recyclerview.widget.LinearLayoutManager;

import com.google.android.material.snackbar.Snackbar;

import java.util.Collections;
import java.util.List;

import bo.bovium.app.R;
import bo.bovium.app.databinding.FragmentPendientesBinding;
import bo.bovium.app.modelo.AvanceEnCola;

/** Avances guardados en este celular y su estado de envío (RNF-04). */
public class PendientesFragment extends Fragment {

    private FragmentPendientesBinding binding;
    private PendientesViewModel vm;
    private ColaAdapter adapter;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor, @Nullable Bundle estado) {
        binding = FragmentPendientesBinding.inflate(inflater, contenedor, false);
        return binding.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estado) {
        super.onViewCreated(vista, estado);
        vm = new ViewModelProvider(this).get(PendientesViewModel.class);

        adapter = new ColaAdapter(vm::descartar);
        binding.lista.setLayoutManager(new LinearLayoutManager(requireContext()));
        binding.lista.setAdapter(adapter);

        binding.botonEnviar.setOnClickListener(v -> {
            vm.enviarAhora();
            Snackbar.make(binding.getRoot(), R.string.enviando_aviso, Snackbar.LENGTH_SHORT).show();
        });

        vm.cola().observe(getViewLifecycleOwner(), this::mostrar);
    }

    private void mostrar(List<AvanceEnCola> avances) {
        List<AvanceEnCola> lista = avances != null ? avances : Collections.emptyList();
        adapter.submitList(lista);

        long pendientes = lista.stream()
                .filter(a -> AvanceEnCola.PENDIENTE.equals(a.estado))
                .count();
        binding.textoResumen.setText(getResources().getQuantityString(
                R.plurals.pendientes_cantidad, (int) pendientes, (int) pendientes));

        boolean vacio = lista.isEmpty();
        binding.textoVacio.setVisibility(vacio ? View.VISIBLE : View.GONE);
        binding.lista.setVisibility(vacio ? View.GONE : View.VISIBLE);
    }

    @Override
    public void onDestroyView() {
        super.onDestroyView();
        binding = null;
    }
}
