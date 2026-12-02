package bo.bovium.app.modelo;

/** ProyectoCatalogoDto: proyecto publicado que ve el inversionista (RF-11). */
public class ProyectoCatalogo {
    public String id;
    public String linea;
    public String nombre;
    public String ubicacion;
    public int plazoMeses;

    public double metaBs;
    public double inversionMinimaBs;
    public double recaudadoBs;
    public double reservadoBs;
    public double cupoDisponibleBs;
    public double porcentajeFinanciado;

    /** Bajo, Medio o Alto. */
    public String nivelRiesgo;
    public String riesgos;
    public Double rendimientoPct;
    public Double costosPct;
    public Double mortalidadPct;
    public Double variacionPct;

    public double financiamientoMinimoBs;
    public double participacionProductorPct;
    public Double comisionPct;
    public String fechaCierrePrevista;
    public int minutosReserva;
}
