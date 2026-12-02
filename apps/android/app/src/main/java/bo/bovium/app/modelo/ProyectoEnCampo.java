package bo.bovium.app.modelo;

/** ProyectoResumenDto: proyecto en ejecución donde el productor registra avances. */
public class ProyectoEnCampo {
    public static final String ENGORDE = "Engorde";
    public static final String LECHERIA = "Lecheria";

    public String id;
    public String nombre;
    /** Engorde o Lecheria. */
    public String linea;
    public String ubicacion;
    public String estado;
}
