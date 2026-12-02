package bo.bovium.app.data.local;

import androidx.annotation.NonNull;
import androidx.room.Entity;
import androidx.room.PrimaryKey;

/** Avance guardado en el celular, esperando a enviarse (o ya enviado/rechazado hasta descartarlo). */
@Entity(tableName = "avances_pendientes")
public class AvancePendiente {

    /** UUID creado en el celular: la API no lo duplica si se reenvía. */
    @PrimaryKey
    @NonNull
    public String id = "";
    public String usuarioId;
    public String proyectoId;
    public String proyectoNombre;
    public String linea;
    public String fechaMedicion;
    public int cabezasVivas;
    public Double pesoPromedioKg;
    public Double litrosPorDia;
    public double latitud;
    public double longitud;
    public String observaciones;
    /** Ruta de la copia de la foto dentro de la carpeta de la cola. */
    public String rutaFoto;
    /** Pendiente, Enviado o Rechazado. */
    public String estado;
    public String estadoServidor;
    public String mensaje;
    public long creadoEn;

    public AvancePendiente() { }
}
