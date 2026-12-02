package bo.bovium.app.ui.inversor;

import android.app.Application;

import androidx.annotation.NonNull;
import androidx.lifecycle.AndroidViewModel;
import androidx.lifecycle.LiveData;
import androidx.lifecycle.MutableLiveData;

import java.util.concurrent.atomic.AtomicLong;

import bo.bovium.app.BoviumApp;
import bo.bovium.app.core.Resultado;
import bo.bovium.app.di.Contenedor;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.modelo.Simulacion;
import bo.bovium.app.modelo.SupuestosSimulacion;

/** Detalle de un proyecto y su simulador (RF-12). */
public class DetalleProyectoViewModel extends AndroidViewModel {

    private final Contenedor contenedor;
    private final MutableLiveData<Resultado<ProyectoCatalogo>> detalle = new MutableLiveData<>();
    private final MutableLiveData<Resultado<Simulacion>> simulacion = new MutableLiveData<>();
    /** Cada simulación pedida tiene un número; solo se publica la última, para no mostrar respuestas viejas. */
    private final AtomicLong secuencia = new AtomicLong();

    public DetalleProyectoViewModel(@NonNull Application aplicacion) {
        super(aplicacion);
        contenedor = BoviumApp.de(aplicacion);
    }

    public LiveData<Resultado<ProyectoCatalogo>> detalle() { return detalle; }

    public LiveData<Resultado<Simulacion>> simulacion() { return simulacion; }

    public void cargarDetalle(String proyectoId) {
        contenedor.ejecutor().execute(() -> detalle.postValue(contenedor.catalogo().detalle(proyectoId)));
    }

    public void simular(String proyectoId, SupuestosSimulacion supuestos) {
        long miNumero = secuencia.incrementAndGet();
        contenedor.ejecutor().execute(() -> {
            Resultado<Simulacion> r = contenedor.catalogo().simular(proyectoId, supuestos);
            if (miNumero == secuencia.get()) simulacion.postValue(r);
        });
    }

    /** Invalida las simulaciones en vuelo (por ejemplo, si el monto ya no es válido). */
    public void descartarPendientes() {
        secuencia.incrementAndGet();
    }
}
