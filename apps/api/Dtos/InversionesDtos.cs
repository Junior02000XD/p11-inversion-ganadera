using System.ComponentModel.DataAnnotations;
using P11.Api.Models;
using P11.Api.Models.Investments;
using P11.Api.Models.Projects;

namespace P11.Api.Dtos;

// Inversión: reserva de cupo, contrato, pago QR, portafolio y constancia (RF-13 a RF-16).

// ---- Entrada ----

/// <summary>RF-13: reservar cupo en un proyecto publicado.</summary>
public class ReservaRequest
{
    [Required(ErrorMessage = "Indica el proyecto.")]
    public Guid? ProyectoId { get; set; }

    [Range(0.01, 1_000_000_000, ErrorMessage = "Indica un monto mayor a 0.")]
    public decimal MontoBs { get; set; }
}

/// <summary>RF-14: pedir el código para firmar. Solo se envía si ya aceptó el contrato y los riesgos.</summary>
public class CodigoContratoRequest
{
    public bool AceptaRiesgos { get; set; }
}

/// <summary>RF-14: aceptar el contrato con el código OTP que llegó por correo.</summary>
public class FirmaContratoRequest
{
    public bool AceptaRiesgos { get; set; }

    [Required(ErrorMessage = "Ingresa el código que te enviamos.")]
    public string Codigo { get; set; } = "";
}

/// <summary>Simula el aviso de la pasarela de pago: aprobado o rechazado.</summary>
public class ConfirmacionPagoRequest
{
    public bool Aprobado { get; set; } = true;
}

// ---- Salida ----

/// <summary>Una inversión, desde la reserva hasta el pago y la constancia.</summary>
public record InversionDto(
    // Datos de la inversión
    Guid Id,
    Guid ProyectoId,
    string Proyecto,
    LineaProductiva Linea,
    decimal MontoBs,
    EstadoInversion Estado,
    DateTimeOffset FechaCreacion,
    DateTimeOffset FechaLimiteReserva,

    // Contrato y pago
    string? VersionContrato,
    DateTimeOffset? FechaFirmaContrato,
    string? ReferenciaPago,
    DateTimeOffset? FechaPago,

    // Participación (después del pago)
    decimal? ParticipacionPct,
    decimal? ParticipacionKg,
    bool ParticipacionDefinitiva,
    string? CodigoConstancia)
{
    public static InversionDto CrearDesde(Inversion i, ProyectoGanadero p) => new(
        Id: i.Id,
        ProyectoId: i.ProyectoId,
        Proyecto: p.Nombre,
        Linea: p.Linea,
        MontoBs: i.MontoBs,
        Estado: i.Estado,
        FechaCreacion: i.FechaCreacion,
        FechaLimiteReserva: i.FechaLimiteReserva,

        VersionContrato: i.VersionContrato,
        FechaFirmaContrato: i.FechaFirmaContrato,
        ReferenciaPago: i.ReferenciaPago,
        FechaPago: i.FechaPago,

        ParticipacionPct: i.ParticipacionPct,
        ParticipacionKg: i.ParticipacionKg,
        ParticipacionDefinitiva: i.ParticipacionDefinitiva,
        CodigoConstancia: i.CodigoConstancia);
}

/// <summary>RF-14: el contrato que se acepta, con su versión.</summary>
public record ContratoDto(
    Guid InversionId,
    string Version,
    string Texto,
    string? Riesgos,
    decimal MontoBs,
    DateTimeOffset FechaReserva,
    DateTimeOffset FechaLimiteReserva);

/// <summary>RF-15: lo que va dentro del QR simulado. Vence junto con la reserva.</summary>
public record PagoQrDto(
    string Referencia,
    decimal MontoBs,
    string ContenidoQr,
    DateTimeOffset FechaReserva,
    DateTimeOffset FechaVencimiento);

/// <summary>RF-26: una participación con el estado de su proyecto y, si ya cerró, lo cobrado y la ganancia o pérdida.</summary>
public record ParticipacionDto(
    InversionDto Inversion,
    EstadoProyecto EstadoProyecto,
    decimal? CobradoBs,
    decimal? ResultadoBs,
    string? ConstanciaCobro);

/// <summary>RF-26: todo lo que el inversionista tiene y tuvo invertido.</summary>
public record PortafolioDto(
    decimal InvertidoActivoBs,
    decimal CobradoBs,
    decimal ResultadoBs,
    IReadOnlyList<ParticipacionDto> Participaciones);

/// <summary>RF-16: constancia de participación.</summary>
public record ConstanciaDto(
    string Codigo,
    string Inversionista,
    string Ci,
    InversionDto Inversion,
    string UbicacionProyecto,
    int PlazoMeses);
