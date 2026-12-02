package bo.bovium.app.modelo;

import java.util.List;

/** SimulacionDto (RF-12). */
public class Simulacion {
    public String proyectoId;
    public double montoBs;
    public double inversionMinimaBs;
    public List<Escenario> escenarios;
    public boolean supuestosPropios;
    public String advertencia;
    public String riesgos;
}
