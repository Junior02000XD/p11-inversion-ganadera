using System.ComponentModel.DataAnnotations;
using P11.Api.Models;
using P11.Api.Models.Operations;
using P11.Api.Models.Projects;

namespace P11.Api.Dtos;

// Ronda, compra, traslado, avance, incidencia y reclamo al seguro (RF-17 a RF-21, RNF-11).
// Los que llevan archivo llegan como formulario (multipart).

// ---- Entrada ----

/// <summary>Compra de ganado con su factura.</summary>
public class CompraRequest
{
    [Required(ErrorMessage = "Indica la fecha de la compra.")]
    public DateOnly? FechaCompra { get; set; }

    [Required(ErrorMessage = "Indica el proveedor."), StringLength(150)]
    public string Proveedor { get; set; } = "";

    [Range(1, 100_000, ErrorMessage = "Indica cuántas cabezas se compraron.")]
    public int CantidadCabezas { get; set; }

    [Range(1, 2_000, ErrorMessage = "Indica el peso promedio en kg.")]
    public decimal PesoPromedioKg { get; set; }

    [Range(0.01, 1_000_000_000, ErrorMessage = "Indica el costo total.")]
    public decimal CostoTotalBs { get; set; }

    [Required(ErrorMessage = "Indica las caravanas que identifican a los animales."), StringLength(300)]
    public string Caravanas { get; set; } = "";

    public IFormFile? Factura { get; set; }
}

/// <summary>Traslado de un lote con su guía GMA (RNF-11).</summary>
public class TrasladoRequest
{
    [Required(ErrorMessage = "Indica el número de guía GMA."), StringLength(40)]
    public string NumeroGuia { get; set; } = "";

    [Required(ErrorMessage = "Indica cuándo se emitió la guía.")]
    public DateOnly? FechaEmisionGuia { get; set; }

    [Required(ErrorMessage = "Indica hasta cuándo vale la guía.")]
    public DateOnly? FechaVencimientoGuia { get; set; }

    [Required(ErrorMessage = "Indica el origen."), StringLength(150)]
    public string Origen { get; set; } = "";

    [Required(ErrorMessage = "Indica el destino."), StringLength(150)]
    public string Destino { get; set; } = "";

    [Required(ErrorMessage = "Indica la fecha de salida.")]
    public DateOnly? FechaSalida { get; set; }

    [Required(ErrorMessage = "Indica la fecha de llegada.")]
    public DateOnly? FechaLlegada { get; set; }

    [Range(1, 100_000, ErrorMessage = "Indica cuántas cabezas salieron.")]
    public int CabezasEnviadas { get; set; }

    [Range(0, 100_000, ErrorMessage = "Indica cuántas cabezas llegaron.")]
    public int CabezasRecibidas { get; set; }

    public IFormFile? Guia { get; set; }
}

/// <summary>Avance productivo. El id lo crea el celular para que reintentar no duplique (RNF-04).</summary>
public class AvanceRequest
{
    [Required(ErrorMessage = "Falta el identificador del avance.")]
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Indica cuándo se midió.")]
    public DateTimeOffset? FechaMedicion { get; set; }

    [Range(0, 100_000, ErrorMessage = "Indica las cabezas vivas.")]
    public int CabezasVivas { get; set; }

    [Range(1, 2_000, ErrorMessage = "El peso promedio debe estar entre 1 y 2.000 kg.")]
    public decimal? PesoPromedioKg { get; set; }

    [Range(0, 1_000_000, ErrorMessage = "Los litros por día no pueden ser negativos.")]
    public decimal? LitrosPorDia { get; set; }

    [Required(ErrorMessage = "Falta la ubicación."), Range(-90, 90, ErrorMessage = "Latitud no válida.")]
    public decimal? Latitud { get; set; }

    [Required(ErrorMessage = "Falta la ubicación."), Range(-180, 180, ErrorMessage = "Longitud no válida.")]
    public decimal? Longitud { get; set; }

    [StringLength(500)]
    public string? Observaciones { get; set; }

    public IFormFile? Foto { get; set; }
}

/// <summary>Decisión con un texto obligatorio: validar o descartar un avance o una incidencia, responder un reclamo.</summary>
public class ResolucionRequest
{
    public bool Aceptar { get; set; }

    [Required(ErrorMessage = "Escribe el motivo."), StringLength(500)]
    public string Texto { get; set; } = "";
}

public class TextoRequest
{
    [Required(ErrorMessage = "Escribe el detalle."), StringLength(500)]
    public string Texto { get; set; } = "";
}

/// <summary>Incidencia con su evidencia (RF-20).</summary>
public class IncidenciaRequest
{
    [Required(ErrorMessage = "Indica el tipo.")]
    public TipoIncidencia? Tipo { get; set; }

    [Required(ErrorMessage = "Indica cuándo pasó.")]
    public DateOnly? FechaOcurrencia { get; set; }

    [Range(0, 100_000, ErrorMessage = "Indica las cabezas afectadas.")]
    public int CabezasAfectadas { get; set; }

    [Required(ErrorMessage = "Describe lo que pasó."), StringLength(500)]
    public string Descripcion { get; set; } = "";

    [Range(0, 1_000_000_000, ErrorMessage = "El gasto no puede ser negativo.")]
    public decimal GastoExtraordinarioBs { get; set; }

    public IFormFile? Evidencia { get; set; }
}

public class ReclamoSeguroRequest
{
    [Required(ErrorMessage = "Indica la aseguradora."), StringLength(120)]
    public string Aseguradora { get; set; } = "";

    [Required(ErrorMessage = "Indica el número de póliza."), StringLength(40)]
    public string NumeroPoliza { get; set; } = "";

    [Range(0.01, 1_000_000_000, ErrorMessage = "Indica el monto reclamado.")]
    public decimal MontoReclamadoBs { get; set; }
}

public class RespuestaSeguroRequest
{
    public bool Pagado { get; set; }

    public decimal? MontoIndemnizadoBs { get; set; }

    [Required(ErrorMessage = "Escribe la respuesta de la aseguradora."), StringLength(500)]
    public string Respuesta { get; set; } = "";
}

// ---- Salida ----

/// <summary>Cómo va o cómo cerró una ronda. La participación es la de quien consulta (solo inversionista).</summary>
public record RondaDto(
    Guid ProyectoId,
    string Proyecto,
    LineaProductiva Linea,
    EstadoRonda Estado,
    EstadoProyecto EstadoProyecto,
    decimal MetaBs,
    decimal FinanciamientoMinimoBs,
    decimal RecaudadoBs,
    int Inversionistas,
    DateTimeOffset FechaApertura,
    DateTimeOffset FechaCierrePrevista,
    DateTimeOffset? FechaCierreReal,
    decimal? MiAporteBs,
    decimal? MiParticipacionPct);

public record ProyectoResumenDto(Guid Id, string Nombre, LineaProductiva Linea, string Ubicacion, EstadoProyecto Estado)
{
    public static ProyectoResumenDto CrearDesde(ProyectoGanadero p) => new(p.Id, p.Nombre, p.Linea, p.Ubicacion, p.Estado);
}

public record TrasladoDto(Guid Id, string NumeroGuia, DateOnly FechaEmisionGuia, DateOnly FechaVencimientoGuia, string Origen, string Destino,
    DateOnly FechaSalida, DateOnly FechaLlegada, int CabezasEnviadas, int CabezasRecibidas, Guid GuiaDocumentoId)
{
    public static TrasladoDto CrearDesde(TrasladoGanado t) => new(t.Id, t.NumeroGuia, t.FechaEmisionGuia, t.FechaVencimientoGuia, t.Origen, t.Destino,
        t.FechaSalida, t.FechaLlegada, t.CabezasEnviadas, t.CabezasRecibidas, t.GuiaDocumentoId);
}

public record LoteDto(Guid Id, DateOnly FechaCompra, string Proveedor, int CantidadCabezas, decimal PesoPromedioKg, decimal CostoTotalBs,
    string Caravanas, Guid FacturaId, int CabezasDespachadas, int CabezasRecibidas, bool TrasladoCompleto, IReadOnlyList<TrasladoDto> Traslados)
{
    public static LoteDto CrearDesde(LoteGanado l) => new(l.Id, l.FechaCompra, l.Proveedor, l.CantidadCabezas, l.PesoPromedioKg, l.CostoTotalBs,
        l.Caravanas, l.FacturaId, l.CabezasDespachadas, l.CabezasRecibidas, l.TrasladoCompleto, l.Traslados.Select(TrasladoDto.CrearDesde).ToList());
}

/// <summary>Compras de un proyecto, con el dinero que queda y los animales que hay.</summary>
public record ComprasProyectoDto(ProyectoResumenDto Proyecto, decimal SaldoBs, ExistenciasGanado Existencias, IReadOnlyList<LoteDto> Lotes);

public record AvanceDto(Guid Id, Guid ProyectoId, DateTimeOffset FechaMedicion, DateTimeOffset FechaRegistro, int CabezasVivas,
    decimal? PesoPromedioKg, decimal? LitrosPorDia, decimal Latitud, decimal Longitud, Guid FotoId, string? Observaciones,
    EstadoAvance Estado, string? MotivoObservacion, string? ComentarioRevision, string CorreoRegistrador)
{
    public static AvanceDto CrearDesde(AvanceProductivo a) => new(a.Id, a.ProyectoId, a.FechaMedicion, a.FechaRegistro, a.CabezasVivas,
        a.PesoPromedioKg, a.LitrosPorDia, a.Latitud, a.Longitud, a.FotoId, a.Observaciones, a.Estado, a.MotivoObservacion, a.ComentarioRevision, a.CorreoRegistrador);
}

public record ReclamoSeguroDto(Guid Id, string Aseguradora, string NumeroPoliza, decimal MontoReclamadoBs, EstadoReclamoSeguro Estado,
    decimal? MontoIndemnizadoBs, string? Respuesta, DateTimeOffset FechaPresentacion, DateTimeOffset? FechaResolucion)
{
    public static ReclamoSeguroDto CrearDesde(ReclamoSeguro r) => new(r.Id, r.Aseguradora, r.NumeroPoliza, r.MontoReclamadoBs, r.Estado,
        r.MontoIndemnizadoBs, r.Respuesta, r.FechaPresentacion, r.FechaResolucion);
}

public record IncidenciaDto(Guid Id, Guid ProyectoId, string Proyecto, TipoIncidencia Tipo, DateOnly FechaOcurrencia, DateTimeOffset FechaReporte,
    int CabezasAfectadas, string Descripcion, decimal GastoExtraordinarioBs, Guid EvidenciaId, EstadoIncidencia Estado, string? PedidoAnalista,
    Guid? CertificadoId, string? Resolucion, DateTimeOffset? FechaCierre, ReclamoSeguroDto? Reclamo)
{
    public static IncidenciaDto CrearDesde(Incidencia i, string proyecto) => new(i.Id, i.ProyectoId, proyecto, i.Tipo, i.FechaOcurrencia, i.FechaReporte,
        i.CabezasAfectadas, i.Descripcion, i.GastoExtraordinarioBs, i.EvidenciaId, i.Estado, i.PedidoAnalista, i.CertificadoId, i.Resolucion, i.FechaCierre,
        i.Reclamo is null ? null : ReclamoSeguroDto.CrearDesde(i.Reclamo));
}
