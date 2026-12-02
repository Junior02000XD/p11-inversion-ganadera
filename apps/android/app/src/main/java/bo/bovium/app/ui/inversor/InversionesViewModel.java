package bo.bovium.app.ui.inversor;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.Portafolio;

/** Portafolio del inversionista: lo activo y lo ya cobrado (RF-26). */
public class InversionesViewModel extends AndroidViewModel {

    private final Contenedor contenedor;
    private final MutableLiveData<Resultado<Portafolio>> portafolio = new MutableLiveData<>();
    private final MutableLiveData<Boolean> cargando = new MutableLiveData<>(false);

    public InversionesViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
    }

    public LiveData<Resultado<Portafolio>> portafolio() { return portafolio; }

    public LiveData<Boolean> cargando() { return cargando; }

    public void cargarSiFalta() {
        if (portafolio.getValue() == null) cargar();
    }

    /** Llamar desde el hilo principal. */
    public void cargar() {
        cargando.setValue(true);
        contenedor.ejecutor().execute(() -> {
            Resultado<Portafolio> r = contenedor.inversiones().portafolio();
            portafolio.postValue(r);
            cargando.postValue(false);
        });
    }
}
