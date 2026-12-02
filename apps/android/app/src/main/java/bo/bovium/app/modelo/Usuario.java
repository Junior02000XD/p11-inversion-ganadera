package bo.bovium.app.modelo;

/** UsuarioActual de la API (`GET /api/auth/yo`, respuesta del login). */
public class Usuario {
    public static final String PRODUCTOR = "Productor";
    public static final String INVERSIONISTA = "Inversionista";

    public String id;
    public String nombre;
    public String correo;
    /** Productor, Inversionista, Analista o Administrador. */
    public String rol;
    /** Pendiente, EnRevision, Verificado o Rechazado. */
    public String estadoVerificacion;
    public boolean consintio;
}
