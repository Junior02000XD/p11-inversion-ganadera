namespace P11.Api.Models.Operations;

/// <summary>Aceptado: en rango. Observado: fuera de rango, espera al analista (RF-19), que lo valida o lo descarta.</summary>
public enum EstadoAvance { Aceptado, Observado, Validado, Descartado }

/// <summary>
/// Control productivo que registra el productor en el campo (RF-18): pesaje en engorde, litros en lechería.
/// El <see cref="Id"/> lo crea el celular: si el mismo avance se envía dos veces, no se duplica (RNF-04).
/// </summary>
public class AvanceProductivo
{
    public Guid Id { get; init; }
    public Guid ProyectoId { get; init; }
    /// <summary>Cuándo se midió en el campo (reloj del celular).</summary>
    public DateTimeOffset FechaMedicion { get; init; }
    /// <summary>Cuándo llegó al servidor. Sin señal puede ser días después.</summary>
    public DateTimeOffset FechaRegistro { get; init; }
    public int CabezasVivas { get; init; }
    /// <summary>Solo engorde.</summary>
    public decimal? PesoPromedioKg { get; init; }
    /// <summary>Solo lechería: litros por día de todo el hato.</summary>
    public decimal? LitrosPorDia { get; init; }
    public decimal Latitud { get; init; }
    public decimal Longitud { get; init; }
    public Guid FotoId { get; init; }
    public string? Observaciones { get; init; }
    public string CorreoRegistrador { get; init; } = "";

    public EstadoAvance Estado { get; private set; } = EstadoAvance.Aceptado;
    public string? MotivoObservacion { get; private set; }
    public string? CorreoRevisor { get; private set; }
    public DateTimeOffset? FechaRevision { get; private set; }
    public string? ComentarioRevision { get; private set; }

    /// <summary>Un avance descartado no sirve para comparar el siguiente.</summary>
    public bool SirveDeReferencia => Estado is EstadoAvance.Aceptado or EstadoAvance.Validado;

    public void MarcarObservado(string motivo)
    {
        Estado = EstadoAvance.Observado;
        MotivoObservacion = motivo;
    }

    public void Revisar(bool validar, string comentario, string correo, DateTimeOffset ahora)
    {
        if (Estado != EstadoAvance.Observado) throw new ReglaNegocioException("Solo se revisa un avance observado.");
        Estado = validar ? EstadoAvance.Validado : EstadoAvance.Descartado;
        ComentarioRevision = comentario;
        CorreoRevisor = correo;
        FechaRevision = ahora;
    }
}
