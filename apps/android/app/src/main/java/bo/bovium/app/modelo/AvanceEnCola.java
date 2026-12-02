package bo.bovium.app.modelo;

/** Un avance guardado en el celular, tal como lo muestra la pantalla de pendientes. */
public class AvanceEnCola {
    public static final String PENDIENTE = "Pendiente";
    public static final String ENVIADO = "Enviado";
    public static final String RECHAZADO = "Rechazado";

    /** UUID creado en el celular: la API no lo guarda dos veces. */
    public String id;
    public String proyectoId;
    public String proyectoNombre;
    public String fechaMedicion;
    /** Pendiente, Enviado o Rechazado. */
    public String estado;
    /** Estado que devolvió la API al enviarlo: Aceptado u Observado. */
    public String estadoServidor;
    /** Motivo de observación o mensaje de rechazo. */
    public String mensaje;
}
