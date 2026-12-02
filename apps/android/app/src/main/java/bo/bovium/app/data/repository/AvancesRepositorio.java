package bo.bovium.app.data.repository;

import androidx.lifecycle.LiveData;

import java.util.List;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.modelo.AvanceEnCola;
import bo.bovium.app.modelo.NuevoAvance;
import bo.bovium.app.modelo.ProyectoEnCampo;

/** Avances productivos con cola sin señal (RF-18, RNF-04). Métodos bloqueantes salvo {@link #cola()}. */
public interface AvancesRepositorio {

    /** Proyectos en ejecución. Sin conexión devuelve éxito con la última copia guardada (vacía si nunca hubo). */
    Resultado<List<ProyectoEnCampo>> proyectos();

    /** Guarda el avance en el celular con un UUID nuevo y programa el envío. Devuelve el id. */
    String encolar(NuevoAvance avance);

    /** Avances del usuario actual guardados en el celular, el más nuevo primero. */
    LiveData<List<AvanceEnCola>> cola();

    /** Envía los pendientes uno por uno. Lo llama el Worker. */
    ResumenEnvio enviarPendientes();

    /** Quita de la lista un avance ya enviado o rechazado (y su foto). */
    void descartar(String id);

    /** Resultado de una pasada de envío. */
    final class ResumenEnvio {
        public int enviados;
        public int rechazados;
        public int pendientes;
        /** Hubo un 401: hay que volver a iniciar sesión antes de reintentar. */
        public boolean requiereSesion;
        /** No hubo conexión: el Worker debe reintentar. */
        public boolean sinConexion;
    }
}
