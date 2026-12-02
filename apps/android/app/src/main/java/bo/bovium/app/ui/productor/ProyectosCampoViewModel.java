package bo.bovium.app.ui.productor;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.MutableLiveData;

import java.util.List;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.ProyectoEnCampo;

/** Proyectos en ejecución del productor. Sobrevive a los giros de pantalla. */
public class ProyectosCampoViewModel extends AndroidViewModel {

    private final Contenedor contenedor;
    private final MutableLiveData<Resultado<List<ProyectoEnCampo>>> resultado = new MutableLiveData<>();
    private final MutableLiveData<Boolean> cargando = new MutableLiveData<>(false);

    public ProyectosCampoViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
        cargar();
    }

    /** Vuelve a pedir la lista (tirar para refrescar o «Reintentar»). */
    public void cargar() {
        cargando.setValue(true);
        contenedor.ejecutor().execute(() -> {
            resultado.postValue(contenedor.avances().proyectos());
            cargando.postValue(false);
        });
    }

    public MutableLiveData<Resultado<List<ProyectoEnCampo>>> resultado() { return resultado; }

    public MutableLiveData<Boolean> cargando() { return cargando; }
}
