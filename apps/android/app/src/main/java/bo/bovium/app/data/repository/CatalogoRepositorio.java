package bo.bovium.app.data.repository;

import java.util.List;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.modelo.Simulacion;
import bo.bovium.app.modelo.SupuestosSimulacion;

/** Catálogo y simulador del inversionista (RF-11, RF-12). Métodos bloqueantes. */
public interface CatalogoRepositorio {
    Resultado<List<ProyectoCatalogo>> listar();

    Resultado<ProyectoCatalogo> detalle(String proyectoId);

    Resultado<Simulacion> simular(String proyectoId, SupuestosSimulacion supuestos);
}
