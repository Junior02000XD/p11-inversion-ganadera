package bo.bovium.app.modelo;

/** InversionDto (RF-13…16). */
public class Inversion {
    public String id;
    public String proyectoId;
    /** Nombre del proyecto. */
    public String proyecto;
    public String linea;
    public double montoBs;
    /** Reservada, Firmada, Pagada, Vencida, Rechazada, Devuelta o Liquidada. */
    public String estado;
    public String fechaCreacion;
    public String fechaLimiteReserva;
    public String fechaPago;
    public Double participacionPct;
    public Double participacionKg;
    public boolean participacionDefinitiva;
    public String codigoConstancia;
}
