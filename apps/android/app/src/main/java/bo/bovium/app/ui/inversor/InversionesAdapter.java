package bo.bovium.app.ui.inversor;

import android.content.Context;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;

import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import java.util.ArrayList;
import java.util.List;

import bo.bovium.app.R;
import bo.bovium.app.databinding.ItemInversionBinding;
import bo.bovium.app.modelo.Inversion;
import bo.bovium.app.modelo.Participacion;
import bo.bovium.app.ui.Formato;

/** Una tarjeta por participación del portafolio. */
public class InversionesAdapter extends RecyclerView.Adapter<InversionesAdapter.Fila> {

    private final List<Participacion> participaciones = new ArrayList<>();

    public void reemplazar(List<Participacion> nuevas) {
        participaciones.clear();
        if (nuevas != null) participaciones.addAll(nuevas);
        notifyDataSetChanged();
    }

    @NonNull
    @Override
    public Fila onCreateViewHolder(@NonNull ViewGroup padre, int tipo) {
        return new Fila(ItemInversionBinding.inflate(LayoutInflater.from(padre.getContext()), padre, false));
    }

    @Override
    public void onBindViewHolder(@NonNull Fila fila, int posicion) {
        fila.vincular(participaciones.get(posicion));
    }

    @Override
    public int getItemCount() {
        return participaciones.size();
    }

    static class Fila extends RecyclerView.ViewHolder {
        private final ItemInversionBinding b;

        Fila(ItemInversionBinding b) {
            super(b.getRoot());
            this.b = b;
        }

        void vincular(Participacion p) {
            Context c = b.getRoot().getContext();
            Inversion i = p.inversion;

            b.proyecto.setText(i.proyecto);
            b.linea.setText(Formato.linea(i.linea));
            b.estado.setText(textoEstadoInversion(c, i.estado));
            colorearEstado(c, i.estado);

            b.aporte.setText(c.getString(R.string.inv_aporte, Formato.bs(i.montoBs)));

            if (i.participacionPct != null && !"Devuelta".equals(i.estado)) {
                int texto = i.participacionDefinitiva ? R.string.inv_participacion : R.string.inv_participacion_provisional;
                b.participacion.setVisibility(View.VISIBLE);
                b.participacion.setText(c.getString(texto, Formato.pct(i.participacionPct)));
            } else {
                b.participacion.setVisibility(View.GONE);
            }

            b.creada.setText(c.getString(R.string.inv_creada, Formato.fecha(i.fechaCreacion)));

            if (p.estadoProyecto != null) {
                b.proyectoEstado.setVisibility(View.VISIBLE);
                b.proyectoEstado.setText(c.getString(R.string.inv_proyecto_estado, textoEstadoProyecto(c, p.estadoProyecto)));
            } else {
                b.proyectoEstado.setVisibility(View.GONE);
            }

            if (p.cobradoBs != null) {
                double resultado = p.resultadoBs == null ? 0 : p.resultadoBs;
                b.cobro.setVisibility(View.VISIBLE);
                b.cobro.setText(c.getString(R.string.inv_cobro, Formato.bs(p.cobradoBs),
                        (resultado >= 0 ? "+" : "") + Formato.bs(resultado)));
                b.cobro.setTextColor(c.getColor(resultado >= 0 ? R.color.ok : R.color.peligro));
            } else {
                b.cobro.setVisibility(View.GONE);
            }

            if (i.codigoConstancia != null && !i.codigoConstancia.isBlank()) {
                b.constancia.setVisibility(View.VISIBLE);
                b.constancia.setText(c.getString(R.string.inv_constancia, i.codigoConstancia));
            } else {
                b.constancia.setVisibility(View.GONE);
            }
        }

        /** Colores del chip: reservada ocre, firmada o pagada acento, liquidada verde, vencida o rechazada rojo. */
        private void colorearEstado(Context c, String estado) {
            int fondo = R.color.tenue;
            int texto = R.color.tenue;
            if ("Reservada".equals(estado)) { fondo = R.color.ocre_suave; texto = R.color.ocre; }
            else if ("Firmada".equals(estado) || "Pagada".equals(estado)) { fondo = R.color.acento_suave; texto = R.color.acento; }
            else if ("Liquidada".equals(estado)) { fondo = R.color.ok_suave; texto = R.color.ok; }
            else if ("Vencida".equals(estado) || "Rechazada".equals(estado) || "Devuelta".equals(estado)) {
                fondo = R.color.peligro_suave;
                texto = R.color.peligro;
            }
            b.estado.setChipBackgroundColorResource(fondo);
            b.estado.setTextColor(c.getColor(texto));
        }

        private static String textoEstadoInversion(Context c, String estado) {
            if (estado == null) return "—";
            switch (estado) {
                case "Reservada": return c.getString(R.string.estado_reservada);
                case "Firmada": return c.getString(R.string.estado_firmada);
                case "Pagada": return c.getString(R.string.estado_pagada);
                case "Vencida": return c.getString(R.string.estado_vencida);
                case "Rechazada": return c.getString(R.string.estado_rechazada);
                case "Devuelta": return c.getString(R.string.estado_devuelta);
                case "Liquidada": return c.getString(R.string.estado_liquidada);
                default: return estado;
            }
        }

        private static String textoEstadoProyecto(Context c, String estado) {
            switch (estado) {
                case "Borrador": return c.getString(R.string.proyecto_borrador);
                case "EnRevision": return c.getString(R.string.proyecto_en_revision);
                case "Rechazado": return c.getString(R.string.proyecto_rechazado);
                case "EnFinanciamiento": return c.getString(R.string.proyecto_en_financiamiento);
                case "CerradoSinFondos": return c.getString(R.string.proyecto_cerrado_sin_fondos);
                case "EnCompraYTraslado": return c.getString(R.string.proyecto_en_compra);
                case "EnEjecucion": return c.getString(R.string.proyecto_en_ejecucion);
                case "Vendido": return c.getString(R.string.proyecto_vendido);
                case "EnLiquidacion": return c.getString(R.string.proyecto_en_liquidacion);
                case "Liquidado": return c.getString(R.string.proyecto_liquidado);
                default: return estado;
            }
        }
    }
}
