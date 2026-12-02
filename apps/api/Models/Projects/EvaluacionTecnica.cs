namespace P11.Api.Models.Projects;

public enum ResultadoEvaluacion { Aprobado, Observado, Rechazado }

/// <summary>
/// RF-09: la revisión del analista, con la visita al predio y el checklist. Un proyecto puede tener varias
/// (una por cada vez que se envía a evaluación). No se edita: una corrección es otra evaluación (RNF-03).
/// </summary>
public class EvaluacionTecnica
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; set; }
    /// <summary>Día de la visita al predio. Puede faltar si se observa o rechaza solo con los documentos.</summary>
    public DateOnly? FechaVisita { get; set; }
    public bool PredioCoincide { get; set; }
    public bool AguaSuficiente { get; set; }
    public bool PasturaSuficiente { get; set; }
    public bool InfraestructuraAdecuada { get; set; }
    public bool SanidadVigente { get; set; }
    public ResultadoEvaluacion Resultado { get; set; }
    public string Observaciones { get; set; } = "";
    public string CorreoAnalista { get; set; } = "";
    public DateTimeOffset FechaRegistro { get; set; }

    /// <summary>Para aprobar hace falta la visita y todo el checklist.</summary>
    public string? ObtenerRequisitoFaltante(DateOnly hoy)
    {
        if (FechaVisita is null) return "No se aprueba sin la visita técnica: indica la fecha.";
        if (FechaVisita > hoy) return "La fecha de la visita no puede ser futura.";
        return PredioCoincide && AguaSuficiente && PasturaSuficiente && InfraestructuraAdecuada && SanidadVigente
            ? null
            : "No se aprueba con puntos del checklist sin cumplir. Si falta algo, observa el proyecto.";
    }
}
