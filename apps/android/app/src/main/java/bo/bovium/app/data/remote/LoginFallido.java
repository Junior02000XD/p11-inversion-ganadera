package bo.bovium.app.data.remote;

/** Cuerpo de error de `POST api/auth/login` (LoginFallido de la API). */
public class LoginFallido {
    public String mensaje;
    /** Solo en 401. */
    public Integer intentosRestantes;
    /** Solo en 423, ISO 8601 con offset. */
    public String bloqueadoHasta;
    /** Solo en 403: el correo todavía no está confirmado. */
    public boolean requiereOtp;
}
