package bo.bovium.app.ui.inversor;

import android.os.Bundle;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;

import bo.bovium.app.R;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.databinding.FragmentInversionesBinding;
import bo.bovium.app.modelo.Portafolio;
import bo.bovium.app.ui.Formato;

/** Portafolio del inversionista: resumen y participaciones (RF-26). */
public class InversionesFragment extends Fragment {

    private FragmentInversionesBinding b;
    private InversionesViewModel vm;
    private InversionesAdapter adaptador;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor, @Nullable Bundle estado) {
        b = FragmentInversionesBinding.inflate(inflater, contenedor, false);
        return b.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estado) {
        super.onViewCreated(vista, estado);
        vm = new ViewModelProvider(this).get(InversionesViewModel.class);

        adaptador = new InversionesAdapter();
        b.lista.setAdapter(adaptador);

        b.swipe.setOnRefreshListener(vm::cargar);
        b.botonReintentar.setOnClickListener(v -> vm.cargar());

        vm.cargando().observe(getViewLifecycleOwner(), cargando -> b.swipe.setRefreshing(Boolean.TRUE.equals(cargando)));
        vm.portafolio().observe(getViewLifecycleOwner(), this::mostrar);
        vm.cargarSiFalta();
    }

    private void mostrar(Resultado<Portafolio> r) {
        if (b == null || r == null) return;
        if (!r.esExito()) {
            adaptador.reemplazar(null);
            mostrarEstado(r.mensaje() != null ? r.mensaje() : getString(R.string.error_cargar), true);
            return;
        }
        Portafolio p = r.datos();
        if (p == null || p.participaciones == null || p.participaciones.isEmpty()) {
            adaptador.reemplazar(null);
            pintarResumen(0, 0, 0);
            mostrarEstado(getString(R.string.inversiones_vacio), false);
            return;
        }
        pintarResumen(p.invertidoActivoBs, p.cobradoBs, p.resultadoBs);
        adaptador.reemplazar(p.participaciones);
        b.panelEstado.setVisibility(View.GONE);
    }

    private void pintarResumen(double invertido, double cobrado, double resultado) {
        b.invertido.setText(Formato.bs(invertido));
        b.cobrado.setText(Formato.bs(cobrado));
        b.resultado.setText((resultado >= 0 ? "+" : "") + Formato.bs(resultado));
        b.resultado.setTextColor(requireContext().getColor(resultado >= 0 ? R.color.ok : R.color.peligro));
    }

    private void mostrarEstado(String texto, boolean conReintentar) {
        b.textoEstado.setText(texto);
        b.botonReintentar.setVisibility(conReintentar ? View.VISIBLE : View.GONE);
        b.panelEstado.setVisibility(View.VISIBLE);
    }

    @Override
    public void onDestroyView() {
        b = null;
        super.onDestroyView();
    }
}
