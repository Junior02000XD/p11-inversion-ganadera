package bo.bovium.app.ui.productor;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;

import java.util.List;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.AvanceEnCola;

/** Cola de avances guardados en el celular. */
public class PendientesViewModel extends AndroidViewModel {

    private final Contenedor contenedor;
    private final LiveData<List<AvanceEnCola>> cola;

    public PendientesViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
        cola = contenedor.avances().cola();
    }

    public LiveData<List<AvanceEnCola>> cola() { return cola; }

    /** Pide el envío de la cola apenas haya red. */
    public void enviarAhora() {
        contenedor.programadorEnvio().programar();
    }

    /** Quita de la lista un avance ya enviado o rechazado. */
    public void descartar(String id) {
        contenedor.ejecutor().execute(() -> contenedor.avances().descartar(id));
    }
}
