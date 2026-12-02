package bo.bovium.app.ui.productor;

import android.view.LayoutInflater;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.DiffUtil;
import androidx.recyclerview.widget.ListAdapter;
import androidx.recyclerview.widget.RecyclerView;

import java.util.Objects;

import bo.bovium.app.R;
import bo.bovium.app.databinding.ItemProyectoCampoBinding;
import bo.bovium.app.modelo.ProyectoEnCampo;

/** Lista de proyectos en campo; cada tarjeta lleva al registro de un avance. */
public class ProyectosCampoAdapter extends ListAdapter<ProyectoEnCampo, ProyectosCampoAdapter.VistaProyecto> {

    /** Qué hacer al tocar «Registrar avance». */
    public interface Accion {
        void registrar(ProyectoEnCampo proyecto);
    }

    private final Accion accion;

    public ProyectosCampoAdapter(Accion accion) {
        super(new DiffUtil.ItemCallback<ProyectoEnCampo>() {
            @Override
            public boolean areItemsTheSame(@NonNull ProyectoEnCampo a, @NonNull ProyectoEnCampo b) {
                return Objects.equals(a.id, b.id);
            }

            @Override
            public boolean areContentsTheSame(@NonNull ProyectoEnCampo a, @NonNull ProyectoEnCampo b) {
                return Objects.equals(a.nombre, b.nombre)
                        && Objects.equals(a.linea, b.linea)
                        && Objects.equals(a.ubicacion, b.ubicacion);
            }
        });
        this.accion = accion;
    }

    @NonNull
    @Override
    public VistaProyecto onCreateViewHolder(@NonNull ViewGroup padre, int tipo) {
        ItemProyectoCampoBinding binding = ItemProyectoCampoBinding.inflate(
                LayoutInflater.from(padre.getContext()), padre, false);
        return new VistaProyecto(binding);
    }

    @Override
    public void onBindViewHolder(@NonNull VistaProyecto vista, int posicion) {
        vista.enlazar(getItem(posicion), accion);
    }

    static final class VistaProyecto extends RecyclerView.ViewHolder {
        private final ItemProyectoCampoBinding binding;

        VistaProyecto(ItemProyectoCampoBinding binding) {
            super(binding.getRoot());
            this.binding = binding;
        }

        void enlazar(ProyectoEnCampo proyecto, Accion accion) {
            var contexto = binding.getRoot().getContext();
            String linea = ProyectoEnCampo.LECHERIA.equals(proyecto.linea)
                    ? contexto.getString(R.string.linea_lecheria)
                    : contexto.getString(R.string.linea_engorde);
            boolean tieneUbicacion = proyecto.ubicacion != null && !proyecto.ubicacion.isBlank();

            binding.textoNombre.setText(proyecto.nombre);
            binding.textoDetalle.setText(tieneUbicacion
                    ? contexto.getString(R.string.proyecto_detalle, linea, proyecto.ubicacion)
                    : linea);
            binding.botonRegistrar.setOnClickListener(v -> accion.registrar(proyecto));
        }
    }
}
