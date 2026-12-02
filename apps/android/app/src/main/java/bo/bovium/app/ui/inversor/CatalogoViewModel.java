package bo.bovium.app.ui.inversor;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import java.util.List;

import bo.bovium.app.di.Contenedor;
import bo.bovium.app.BoviumApp;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.modelo.ProyectoCatalogo;

/** Proyectos en financiamiento para el inversionista (RF-11). */
public class CatalogoViewModel extends AndroidViewModel {

    private final Contenedor contenedor;
    private final MutableLiveData<Resultado<List<ProyectoCatalogo>>> resultado = new MutableLiveData<>();
    private final MutableLiveData<Boolean> cargando = new MutableLiveData<>(false);

    public CatalogoViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
    }

    public LiveData<Resultado<List<ProyectoCatalogo>>> resultado() { return resultado; }

    public LiveData<Boolean> cargando() { return cargando; }

    /** Carga solo la primera vez; después de girar el celular se reusa lo ya cargado. */
    public void cargarSiFalta() {
        if (resultado.getValue() == null) cargar();
    }

    /** Vuelve a pedir el catálogo (tirar para actualizar o «Reintentar»). Llamar desde el hilo principal. */
    public void cargar() {
        cargando.setValue(true);
        contenedor.ejecutor().execute(() -> {
            Resultado<List<ProyectoCatalogo>> r = contenedor.catalogo().listar();
            resultado.postValue(r);
            cargando.postValue(false);
        });
    }
}
