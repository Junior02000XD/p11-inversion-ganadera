package bo.bovium.app.ui.productor;

import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.core.content.ContextCompat;
import androidx.recyclerview.widget.DiffUtil;
import androidx.recyclerview.widget.ListAdapter;
import androidx.recyclerview.widget.RecyclerView;

import java.time.OffsetDateTime;
import java.time.format.DateTimeFormatter;
import java.time.format.DateTimeParseException;
import java.util.Locale;
import java.util.Objects;

import bo.bovium.app.R;
import bo.bovium.app.databinding.ItemAvanceColaBinding;
import bo.bovium.app.modelo.AvanceEnCola;

/** Una fila por avance guardado en el celular, con su estado de envío. */
public class ColaAdapter extends ListAdapter<AvanceEnCola, ColaAdapter.VistaAvance> {

    /** Qué hacer al tocar «Quitar». */
    public interface AlQuitar {
        void quitar(String id);
    }

    private static final DateTimeFormatter FORMATO = DateTimeFormatter.ofPattern("dd/MM/yyyy HH:mm", Locale.ROOT);

    private final AlQuitar alQuitar;

    public ColaAdapter(AlQuitar alQuitar) {
        super(new DiffUtil.ItemCallback<AvanceEnCola>() {
            @Override
            public boolean areItemsTheSame(@NonNull AvanceEnCola a, @NonNull AvanceEnCola b) {
                return Objects.equals(a.id, b.id);
            }

            @Override
            public boolean areContentsTheSame(@NonNull AvanceEnCola a, @NonNull AvanceEnCola b) {
                return Objects.equals(a.proyectoNombre, b.proyectoNombre)
                        && Objects.equals(a.fechaMedicion, b.fechaMedicion)
                        && Objects.equals(a.estado, b.estado)
                        && Objects.equals(a.estadoServidor, b.estadoServidor)
                        && Objects.equals(a.mensaje, b.mensaje);
            }
        });
        this.alQuitar = alQuitar;
    }

    @NonNull
    @Override
    public VistaAvance onCreateViewHolder(@NonNull ViewGroup padre, int tipo) {
        ItemAvanceColaBinding binding = ItemAvanceColaBinding.inflate(
                LayoutInflater.from(padre.getContext()), padre, false);
        return new VistaAvance(binding);
    }

    @Override
    public void onBindViewHolder(@NonNull VistaAvance vista, int posicion) {
        vista.enlazar(getItem(posicion), alQuitar);
    }

    static final class VistaAvance extends RecyclerView.ViewHolder {
        private final ItemAvanceColaBinding binding;

        VistaAvance(ItemAvanceColaBinding binding) {
            super(binding.getRoot());
            this.binding = binding;
        }

        void enlazar(AvanceEnCola avance, AlQuitar alQuitar) {
            var contexto = binding.getRoot().getContext();
            binding.textoProyecto.setText(avance.proyectoNombre);
            binding.textoFecha.setText(formatear(avance.fechaMedicion));

            boolean pendiente = AvanceEnCola.PENDIENTE.equals(avance.estado);
            boolean enviado = AvanceEnCola.ENVIADO.equals(avance.estado);
            boolean rechazado = AvanceEnCola.RECHAZADO.equals(avance.estado);
            boolean observado = enviado && "Observado".equals(avance.estadoServidor);

            int texto;
            int fondo;
            int color;
            if (pendiente) {
                texto = R.string.estado_pendiente;
                fondo = R.color.ocre_suave;
                color = R.color.ocre;
            } else if (rechazado) {
                texto = R.string.estado_rechazado;
                fondo = R.color.peligro_suave;
                color = R.color.peligro;
            } else if (observado) {
                texto = R.string.estado_observado;
                fondo = R.color.ok_suave;
                color = R.color.ok;
            } else {
                texto = R.string.estado_aceptado;
                fondo = R.color.ok_suave;
                color = R.color.ok;
            }
            binding.chipEstado.setText(texto);
            binding.chipEstado.setChipBackgroundColorResource(fondo);
            binding.chipEstado.setTextColor(ContextCompat.getColor(contexto, color));

            // Motivo de observación o mensaje de rechazo
            boolean hayMensaje = (observado || rechazado) && avance.mensaje != null && !avance.mensaje.isBlank();
            if (hayMensaje) {
                binding.textoMensaje.setText(observado
                        ? contexto.getString(R.string.mensaje_observado, avance.mensaje)
                        : avance.mensaje);
            }
            binding.textoMensaje.setVisibility(hayMensaje ? View.VISIBLE : View.GONE);

            // Solo se puede quitar lo que ya no espera envío
            boolean quitable = !pendiente;
            binding.botonQuitar.setVisibility(quitable ? View.VISIBLE : View.GONE);
            binding.botonQuitar.setOnClickListener(v -> alQuitar.quitar(avance.id));
        }

        private static String formatear(String fechaIso) {
            try {
                return OffsetDateTime.parse(fechaIso).format(FORMATO);
            } catch (DateTimeParseException | NullPointerException e) {
                return fechaIso;
            }
        }
    }
}
