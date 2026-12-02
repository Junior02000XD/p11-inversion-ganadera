package bo.bovium.app;

import android.app.Application;
import android.content.Context;

import bo.bovium.app.di.Contenedor;

/** Punto de arranque: crea el único {@link Contenedor} de dependencias. */
public class BoviumApp extends Application {

    private Contenedor contenedor;

    @Override
    public void onCreate() {
        super.onCreate();
        contenedor = new Contenedor(this);
    }

    public Contenedor contenedor() {
        return contenedor;
    }

    /** Atajo para ViewModels, Workers y Fragments. */
    public static Contenedor de(Context contexto) {
        return ((BoviumApp) contexto.getApplicationContext()).contenedor();
    }
}
