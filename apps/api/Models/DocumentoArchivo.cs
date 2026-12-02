namespace P11.Api.Models;

/// <summary>Archivo subido por un usuario: identidad, documentos del predio o evidencia de un proyecto. En disco está cifrado (RNF-02).</summary>
public class DocumentoArchivo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UsuarioId { get; set; }
    /// <summary>Solo en las evidencias: el proyecto al que pertenecen. Null en identidad y predio.</summary>
    public Guid? ProyectoId { get; set; }
    public TipoDocumento Tipo { get; set; }
    public string NombreOriginal { get; set; } = "";
    public string ContentType { get; set; } = "";
    /// <summary>Nombre del archivo cifrado dentro de la carpeta de archivos.</summary>
    public string ArchivoCifrado { get; set; } = "";
    public DateTimeOffset FechaCarga { get; set; } = DateTimeOffset.UtcNow;
    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Pendiente;
    public string? Motivo { get; set; }
    public string? CorreoRevisor { get; set; }
    public DateTimeOffset? FechaRevision { get; set; }

    /// <summary>Documentos de identidad (RF-03).</summary>
    public static readonly TipoDocumento[] TiposIdentidad = [TipoDocumento.CiFrente, TipoDocumento.CiDorso, TipoDocumento.Selfie];

    /// <summary>Documentos del predio (RF-05).</summary>
    public static readonly TipoDocumento[] TiposPredio = [TipoDocumento.Runsa, TipoDocumento.TituloPropiedad, TipoDocumento.ContratoAlquiler];
}
