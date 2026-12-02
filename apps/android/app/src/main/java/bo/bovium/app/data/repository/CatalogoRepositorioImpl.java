package bo.bovium.app.data.repository;

import java.util.ArrayList;
import java.util.List;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.data.remote.ApiBovium;
import bo.bovium.app.data.remote.LectorErrores;
import bo.bovium.app.modelo.ProyectoCatalogo;
import bo.bovium.app.modelo.Simulacion;
import bo.bovium.app.modelo.SupuestosSimulacion;

/** Catálogo y simulador vía API. */
public class CatalogoRepositorioImpl implements CatalogoRepositorio {

    private final ApiBovium api;

    public CatalogoRepositorioImpl(ApiBovium api) {
        this.api = api;
    }

    @Override
    public Resultado<List<ProyectoCatalogo>> listar() {
        Resultado<List<ProyectoCatalogo>> r = LectorErrores.ejecutar(api.catalogo());
        if (r.esExito() && r.datos() == null) return Resultado.exito(new ArrayList<>());
        return r;
    }

    @Override
    public Resultado<ProyectoCatalogo> detalle(String proyectoId) {
        return LectorErrores.ejecutar(api.proyectoCatalogo(proyectoId));
    }

    @Override
    public Resultado<Simulacion> simular(String proyectoId, SupuestosSimulacion s) {
        return LectorErrores.ejecutar(api.simular(proyectoId, s));
    }
}
