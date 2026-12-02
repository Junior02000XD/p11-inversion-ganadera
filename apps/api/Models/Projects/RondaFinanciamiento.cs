namespace P11.Api.Models.Projects;

public enum EstadoRonda { Abierta, Financiada, SinFondos }

/// <summary>
/// La ventana de tiempo en que un proyecto publicado recauda dinero (RF-17). Cierra en su fecha, o antes
/// si la meta ya está pagada. Guarda cuánto se recaudó: sobre ese total se calculan las participaciones.
/// </summary>
public class RondaFinanciamiento
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; private set; }
    public DateTimeOffset FechaApertura { get; private set; }
    public DateTimeOffset FechaCierrePrevista { get; private set; }
    public DateTimeOffset? FechaCierreReal { get; private set; }
    public EstadoRonda Estado { get; private set; } = EstadoRonda.Abierta;
    /// <summary>Null mientras está abierta: lo recaudado hasta el momento se calcula sumando las inversiones pagadas.</summary>
    public decimal? MontoRecaudadoBs { get; private set; }

    public static RondaFinanciamiento Abrir(Guid proyectoId, DateTimeOffset ahora, int diasRonda) => new()
    {
        ProyectoId = proyectoId,
        FechaApertura = ahora,
        FechaCierrePrevista = ahora.AddDays(diasRonda),
    };

    public bool AceptaInversiones(DateTimeOffset ahora) => Estado == EstadoRonda.Abierta && ahora < FechaCierrePrevista;

    public void Cerrar(decimal recaudadoBs, bool financiada, DateTimeOffset ahora)
    {
        if (Estado != EstadoRonda.Abierta) throw new ReglaNegocioException("La ronda ya está cerrada.");
        Estado = financiada ? EstadoRonda.Financiada : EstadoRonda.SinFondos;
        MontoRecaudadoBs = recaudadoBs;
        FechaCierreReal = ahora;
    }
}
