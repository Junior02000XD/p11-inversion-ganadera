package bo.bovium.app.ui.inversor;

import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.text.Editable;
import android.text.TextWatcher;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.TextView;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;
import androidx.fragment.app.Fragment;
import androidx.lifecycle.ViewModelProvider;

import com.google.android.material.slider.Slider;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;

import bo.bovium.app.R;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.databinding.FragmentDetalleProyectoBinding;
import bo.bovium.app.databinding.ItemEscenarioBinding;
import bo.bovium.app.modelo.Escenario;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.modelo.Simulacion;
import bo.bovium.app.modelo.SupuestosSimulacion;
import bo.bovium.app.ui.Argumentos;
import bo.bovium.app.ui.Formato;

/** Detalle del proyecto con el simulador de escenarios (RF-12). */
public class DetalleProyectoFragment extends Fragment {

    // Índices de los cuatro supuestos que mueve el inversionista.
    private static final int RENDIMIENTO = 0;
    private static final int COSTOS = 1;
    private static final int MORTALIDAD = 2;
    private static final int VARIACION = 3;
    private static final float[] MINIMO = {-100f, 0f, 0f, 0f};
    private static final float[] MAXIMO = {300f, 100f, 100f, 100f};
    /** Paso de los deslizadores: el Slider exige que cada valor caiga en la grilla. */
    private static final float PASO = 0.5f;
    private static final long ESPERA_MS = 300;

    private FragmentDetalleProyectoBinding b;
    private DetalleProyectoViewModel vm;
    private String proyectoId;
    /** Se fija la primera vez que llega el proyecto; después de girar el celular no se reinicia. */
    private ProyectoCatalogo proyecto;
    private final Double[] analista = new Double[4];
    /** Valor que mueve el usuario. Null = valor del analista (no se envía). */
    private final Double[] valores = new Double[4];
    private Slider[] sliders;
    private TextView[] valoresTexto;
    private final Handler handler = new Handler(Looper.getMainLooper());
    private final Runnable simularPendiente = this::simularAhora;

    @Nullable
    @Override
    public View onCreateView(@NonNull LayoutInflater inflater, @Nullable ViewGroup contenedor, @Nullable Bundle estado) {
        b = FragmentDetalleProyectoBinding.inflate(inflater, contenedor, false);
        return b.getRoot();
    }

    @Override
    public void onViewCreated(@NonNull View vista, @Nullable Bundle estado) {
        super.onViewCreated(vista, estado);
        vm = new ViewModelProvider(this).get(DetalleProyectoViewModel.class);
        proyectoId = requireArguments().getString(Argumentos.PROYECTO_ID);

        sliders = new Slider[]{b.sliderRendimiento, b.sliderCostos, b.sliderMortalidad, b.sliderVariacion};
        valoresTexto = new TextView[]{b.valorRendimiento, b.valorCostos, b.valorMortalidad, b.valorVariacion};
        for (int i = 0; i < sliders.length; i++) configurarSlider(i);

        b.botonReintentar.setOnClickListener(v -> cargar());
        b.botonRestablecer.setOnClickListener(v -> restablecer());
        b.monto.addTextChangedListener(new TextWatcher() {
            @Override public void beforeTextChanged(CharSequence texto, int inicio, int cuenta, int despues) { }
            @Override public void onTextChanged(CharSequence texto, int inicio, int antes, int cuenta) { }
            @Override public void afterTextChanged(Editable editable) { programarSimulacion(); }
        });

        vm.detalle().observe(getViewLifecycleOwner(), this::mostrarDetalle);
        vm.simulacion().observe(getViewLifecycleOwner(), this::mostrarSimulacion);

        if (vm.detalle().getValue() == null) cargar();
    }

    private void cargar() {
        b.progresoCarga.setVisibility(View.VISIBLE);
        b.panelError.setVisibility(View.GONE);
        vm.cargarDetalle(proyectoId);
    }

    /** Rango y paso de cada deslizador; deben fijarse antes de poner valores. */
    private void configurarSlider(int i) {
        Slider s = sliders[i];
        s.setValueFrom(MINIMO[i]);
        s.setValueTo(MAXIMO[i]);
        s.setStepSize(PASO);
        s.setLabelFormatter(Formato::pct);
        s.addOnChangeListener((slider, valor, desdeUsuario) -> {
            if (!desdeUsuario) return;
            valores[i] = (double) valor;
            valoresTexto[i].setText(Formato.pct(valor));
            programarSimulacion();
        });
    }

    private void mostrarDetalle(Resultado<ProyectoCatalogo> r) {
        if (b == null || r == null) return;
        if (!r.esExito()) {
            b.progresoCarga.setVisibility(View.GONE);
            b.contenido.setVisibility(View.GONE);
            b.textoError.setText(r.mensaje() != null ? r.mensaje() : getString(R.string.error_cargar));
            b.panelError.setVisibility(View.VISIBLE);
            return;
        }
        b.progresoCarga.setVisibility(View.GONE);
        b.panelError.setVisibility(View.GONE);
        b.contenido.setVisibility(View.VISIBLE);
        pintarProyecto(r.datos());
    }

    private void pintarProyecto(ProyectoCatalogo p) {
        b.nombre.setText(p.nombre);
        b.lineaUbicacion.setText(Formato.linea(p.linea) + " · " + (p.ubicacion == null ? "—" : p.ubicacion));
        b.riesgo.setText(CatalogoAdapter.textoRiesgo(requireContext(), p.nivelRiesgo));
        CatalogoAdapter.pintarRiesgo(requireContext(), b.riesgo, p.nivelRiesgo);

        int porcentaje = (int) Math.round(Math.min(100, Math.max(0, p.porcentajeFinanciado)));
        b.progreso.setProgress(porcentaje);
        b.recaudado.setText(getString(R.string.detalle_recaudado,
                Formato.bs(p.recaudadoBs), Formato.bs(p.metaBs), Formato.pct(p.porcentajeFinanciado)));
        b.falta.setText(getString(R.string.detalle_falta, Formato.bs(p.cupoDisponibleBs)));
        b.minimoArranque.setText(getString(R.string.detalle_minimo_arranque, Formato.bs(p.financiamientoMinimoBs)));
        b.minima.setText(getString(R.string.detalle_minima, Formato.bs(p.inversionMinimaBs)));
        b.plazo.setText(getString(R.string.detalle_plazo, p.plazoMeses));
        b.productor.setText(getString(R.string.detalle_productor, Formato.pct(p.participacionProductorPct)));
        b.comision.setText(getString(R.string.detalle_comision, Formato.pct(p.comisionPct == null ? 0 : p.comisionPct)));
        b.cierre.setText(getString(R.string.detalle_cierre, Formato.fecha(p.fechaCierrePrevista)));
        b.riesgos.setText(p.riesgos == null || p.riesgos.isBlank()
                ? getString(R.string.detalle_sin_riesgos)
                : getString(R.string.detalle_riesgos, p.riesgos));

        if (proyecto == null) {
            proyecto = p;
            analista[RENDIMIENTO] = p.rendimientoPct;
            analista[COSTOS] = p.costosPct;
            analista[MORTALIDAD] = p.mortalidadPct;
            analista[VARIACION] = p.variacionPct;
            for (int i = 0; i < valores.length; i++) valores[i] = analista[i];
            b.monto.setText(numeroSinCeros(p.inversionMinimaBs));
        }
        pintarSupuestos();
        programarSimulacion();
    }

    /** Muestra cada supuesto: con el valor del analista, o «valor del analista» si no tiene uno. */
    private void pintarSupuestos() {
        for (int i = 0; i < sliders.length; i++) {
            Double v = valores[i];
            if (v == null) {
                sliders[i].setEnabled(false);
                valoresTexto[i].setText(R.string.valor_del_analista);
            } else {
                sliders[i].setEnabled(analista[i] != null);
                sliders[i].setValue(aGrilla(v, i));
                valoresTexto[i].setText(Formato.pct(v));
            }
        }
    }

    /** Lleva el valor al rango del Slider y a la grilla de PASO (sin cambiar el dato guardado). */
    private static float aGrilla(double v, int i) {
        float acotado = Math.min(MAXIMO[i], Math.max(MINIMO[i], (float) v));
        return Math.round(acotado / PASO) * PASO;
    }

    private void restablecer() {
        for (int i = 0; i < valores.length; i++) valores[i] = analista[i];
        pintarSupuestos();
        programarSimulacion();
    }

    /** Espera 300 ms sin cambios antes de pedir la simulación. */
    private void programarSimulacion() {
        handler.removeCallbacks(simularPendiente);
        handler.postDelayed(simularPendiente, ESPERA_MS);
    }

    private void simularAhora() {
        if (b == null || proyecto == null) return;
        Double monto = leerMonto();
        if (monto == null) {
            b.campoMonto.setError(getString(R.string.monto_invalido));
            ocultarResultados();
            vm.descartarPendientes();
            return;
        }
        if (monto < proyecto.inversionMinimaBs) {
            b.campoMonto.setError(getString(R.string.monto_minimo, Formato.bs(proyecto.inversionMinimaBs)));
            ocultarResultados();
            vm.descartarPendientes();
            return;
        }
        b.campoMonto.setError(null);

        SupuestosSimulacion s = new SupuestosSimulacion();
        s.montoBs = monto;
        s.rendimientoPct = enviar(RENDIMIENTO);
        s.costosPct = enviar(COSTOS);
        s.mortalidadPct = enviar(MORTALIDAD);
        s.variacionPct = enviar(VARIACION);
        vm.simular(proyectoId, s);
    }

    /** Solo se manda un supuesto si difiere del valor del analista; si no, la API usa el del analista. */
    private Double enviar(int i) {
        Double v = valores[i];
        if (v == null) return null;
        if (analista[i] != null && Math.abs(v - analista[i]) < 1e-9) return null;
        return v;
    }

    /** Monto escrito, o null si no es un número. Acepta coma o punto decimal. */
    private Double leerMonto() {
        if (b.monto.getText() == null) return null;
        String texto = b.monto.getText().toString().trim().replace(',', '.');
        if (texto.isEmpty()) return null;
        try {
            return Double.parseDouble(texto);
        } catch (NumberFormatException e) {
            return null;
        }
    }

    private void mostrarSimulacion(Resultado<Simulacion> r) {
        if (b == null || r == null) return;
        if (r.esExito()) {
            b.textoErrorSimulacion.setVisibility(View.GONE);
            pintarResultados(r.datos());
        } else {
            ocultarResultados();
            mostrarErrores(r);
        }
    }

    private void mostrarErrores(Resultado<Simulacion> r) {
        List<String> otros = new ArrayList<>();
        boolean montoConError = false;
        for (Map.Entry<String, List<String>> e : r.erroresPorCampo().entrySet()) {
            if ("montoBs".equalsIgnoreCase(e.getKey())) {
                b.campoMonto.setError(String.join(" ", e.getValue()));
                montoConError = true;
            } else {
                otros.addAll(e.getValue());
            }
        }
        if (!otros.isEmpty()) {
            b.textoErrorSimulacion.setText(String.join("\n", otros));
            b.textoErrorSimulacion.setVisibility(View.VISIBLE);
        } else if (!montoConError) {
            b.textoErrorSimulacion.setText(r.mensaje() != null ? r.mensaje() : getString(R.string.error_cargar));
            b.textoErrorSimulacion.setVisibility(View.VISIBLE);
        } else {
            b.textoErrorSimulacion.setVisibility(View.GONE);
        }
    }

    private void ocultarResultados() {
        b.contenedorResultados.setVisibility(View.GONE);
    }

    private void pintarResultados(Simulacion s) {
        b.listaEscenarios.removeAllViews();
        for (Escenario e : s.escenarios) {
            ItemEscenarioBinding fila = ItemEscenarioBinding.inflate(getLayoutInflater(), b.listaEscenarios, false);
            fila.escenarioTipo.setText(e.tipo);
            fila.escenarioSupuestos.setText(getString(R.string.escenario_supuestos,
                    Formato.pct(e.rendimientoPct), Formato.pct(e.costosPct), Formato.pct(e.mortalidadPct)));
            fila.escenarioValor.setText(getString(R.string.escenario_valor, Formato.bs(e.valorEstimadoBs)));
            fila.escenarioComision.setText(getString(R.string.escenario_comision,
                    Formato.bs(e.comisionBs), Formato.bs(e.parteProductorBs)));
            boolean positivo = e.resultadoBs >= 0;
            fila.escenarioResultado.setText(getString(R.string.escenario_resultado,
                    (positivo ? "+" : "") + Formato.bs(e.resultadoBs)));
            fila.escenarioResultado.setTextColor(requireContext().getColor(positivo ? R.color.ok : R.color.peligro));
            b.listaEscenarios.addView(fila.getRoot());
        }
        b.chipSupuestosPropios.setVisibility(s.supuestosPropios ? View.VISIBLE : View.GONE);
        // RNF-06: la advertencia va siempre con los resultados.
        b.advertencia.setText(s.advertencia == null ? "" : s.advertencia);
        b.contenedorResultados.setVisibility(View.VISIBLE);
    }

    /** 1000 → «1000»; 1234.5 → «1234.5». */
    private static String numeroSinCeros(double v) {
        return v == Math.rint(v) ? String.valueOf((long) v) : String.valueOf(v);
    }

    @Override
    public void onDestroyView() {
        handler.removeCallbacks(simularPendiente);
        b = null;
        super.onDestroyView();
    }
}
