package bo.bovium.app.modelo;

/** Avance que el productor carga en el celular, antes de encolarlo (RF-18, RNF-04). */
public class NuevoAvance {
    public String proyectoId;
    public String proyectoNombre;
    /** Engorde o Lecheria: define si va peso o litros. */
    public String linea;
    /** ISO 8601 con offset, p. ej. 2026-12-02T10:15:00-04:00. */
    public String fechaMedicion;
    public int cabezasVivas;
    /** Solo Engorde. */
    public Double pesoPromedioKg;
    /** Solo Lechería. */
    public Double litrosPorDia;
    public double latitud;
    public double longitud;
    public String observaciones;
    /** Ruta absoluta de la foto JPEG ya achicada. */
    public String rutaFoto;
}
