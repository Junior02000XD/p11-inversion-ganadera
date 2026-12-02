package bo.bovium.app.data.repository;

import java.util.ArrayList;
import java.util.List;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.data.remote.ApiBovium;
import bo.bovium.app.data.remote.LectorErrores;
import bo.bovium.app.modelo.Inversion;
import bo.bovium.app.modelo.Portafolio;

/** Inversiones y portafolio vía API. */
public class InversionesRepositorioImpl implements InversionesRepositorio {

    private final ApiBovium api;

    public InversionesRepositorioImpl(ApiBovium api) {
        this.api = api;
    }

    @Override
    public Resultado<List<Inversion>> listar() {
        Resultado<List<Inversion>> r = LectorErrores.ejecutar(api.inversiones());
        if (r.esExito() && r.datos() == null) return Resultado.exito(new ArrayList<>());
        return r;
    }

    @Override
    public Resultado<Portafolio> portafolio() {
        return LectorErrores.ejecutar(api.portafolio());
    }
}
