package bo.bovium.app.ui.inversor;

import android.content.Context;
import android.view.LayoutInflater;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import com.google.android.material.chip.Chip;

import androidx.recyclerview.widget.RecyclerView;

import java.util.ArrayList;
import java.util.List;

import bo.bovium.app.R;
import bo.bovium.app.databinding.ItemProyectoCatalogoBinding;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.ui.Formato;

/** Tarjetas del catálogo. Al tocar una se abre el detalle con su simulador. */
public class CatalogoAdapter extends RecyclerView.Adapter<CatalogoAdapter.Fila> {

    public interface AlElegir {
        void proyecto(ProyectoCatalogo proyecto);
    }

    private final List<ProyectoCatalogo> proyectos = new ArrayList<>();
    private final AlElegir alElegir;

    public CatalogoAdapter(AlElegir alElegir) {
        this.alElegir = alElegir;
    }

    public void reemplazar(List<ProyectoCatalogo> nuevos) {
        proyectos.clear();
        if (nuevos != null) proyectos.addAll(nuevos);
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public Fila onCreateViewHolder(@NonNull ViewGroup padre, int tipo) {
        ItemProyectoCatalogoBinding b = ItemProyectoCatalogoBinding.inflate(
                LayoutInflater.from(padre.getContext()), padre, false);
        return new Fila(b);
    }

    @Override
    public void onBindViewHolder(@NonNull Fila fila, int posicion) {
        fila.vincular(proyectos.get(posicion), alElegir);
    }

    @Override
    public int getItemCount() {
        return proyectos.size();
    }

    /** Texto del nivel de riesgo (Bajo, Medio o Alto). Compartido con el detalle. */
    static String textoRiesgo(Context c, String nivel) {
        if ("Bajo".equals(nivel)) return c.getString(R.string.riesgo_bajo);
        if ("Medio".equals(nivel)) return c.getString(R.string.riesgo_medio);
        if ("Alto".equals(nivel)) return c.getString(R.string.riesgo_alto);
        return "—";
    }

    /** Colores del chip de riesgo: Bajo verde, Medio ocre, Alto rojo. */
    static void pintarRiesgo(Context c, Chip chip, String nivel) {
        int fondo = R.color.tenue;
        int texto = R.color.tenue;
        if ("Bajo".equals(nivel)) { fondo = R.color.ok_suave; texto = R.color.ok; }
        else if ("Medio".equals(nivel)) { fondo = R.color.ocre_suave; texto = R.color.ocre; }
        else if ("Alto".equals(nivel)) { fondo = R.color.peligro_suave; texto = R.color.peligro; }
        chip.setChipBackgroundColorResource(fondo);
        chip.setTextColor(c.getColor(texto));
    }

    static class Fila extends RecyclerView.ViewHolder {
        private final ItemProyectoCatalogoBinding b;

        Fila(ItemProyectoCatalogoBinding b) {
            super(b.getRoot());
            this.b = b;
        }

        void vincular(ProyectoCatalogo p, AlElegir alElegir) {
            Context c = b.getRoot().getContext();
            b.nombre.setText(p.nombre);
            b.lineaUbicacion.setText(c.getString(R.string.catalogo_linea_ubicacion,
                    Formato.linea(p.linea),
                    p.ubicacion == null ? "—" : p.ubicacion,
                    p.plazoMeses));

            b.riesgo.setText(textoRiesgo(c, p.nivelRiesgo));
            pintarRiesgo(c, b.riesgo, p.nivelRiesgo);

            int porcentaje = (int) Math.round(Math.min(100, Math.max(0, p.porcentajeFinanciado)));
            b.progreso.setProgress(porcentaje);
            b.recaudado.setText(c.getString(R.string.catalogo_recaudado,
                    Formato.bs(p.recaudadoBs), Formato.bs(p.metaBs), Formato.pct(p.porcentajeFinanciado)));
            b.falta.setText(c.getString(R.string.catalogo_falta, Formato.bs(p.cupoDisponibleBs)));
            b.minima.setText(c.getString(R.string.catalogo_minima, Formato.bs(p.inversionMinimaBs)));

            b.getRoot().setOnClickListener(v -> alElegir.proyecto(p));
        }
    }
}
