package bo.bovium.app.data.remote;

/** LoginRequest. */
public class LoginPeticion {
    public final String correo;
    public final String contrasena;

    public LoginPeticion(String correo, String contrasena) {
        this.correo = correo;
        this.contrasena = contrasena;
    }
}
