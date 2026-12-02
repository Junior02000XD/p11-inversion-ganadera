package bo.bovium.app.data.repository;

import java.util.List;

import bo.bovium.app.core.Resultado;
import bo.bovium.app.modelo.Inversion;
import bo.bovium.app.modelo.Portafolio;

/** Inversiones y portafolio del inversionista (RF-13…16, RF-26). Métodos bloqueantes. */
public interface InversionesRepositorio {
    Resultado<List<Inversion>> listar();

    Resultado<Portafolio> portafolio();
}
