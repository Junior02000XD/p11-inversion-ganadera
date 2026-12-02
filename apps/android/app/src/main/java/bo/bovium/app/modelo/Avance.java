package bo.bovium.app.modelo;

/** AvanceDto: lo que devuelve la API al registrar un avance. */
public class Avance {
    public String id;
    public String proyectoId;
    public String fechaMedicion;
    public int cabezasVivas;
    public Double pesoPromedioKg;
    public Double litrosPorDia;
    /** Aceptado, Observado, Validado o Descartado. */
    public String estado;
    public String motivoObservacion;
}
