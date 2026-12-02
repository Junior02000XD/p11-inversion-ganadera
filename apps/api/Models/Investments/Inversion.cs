using P11.Api.Models.Projects;

namespace P11.Api.Models.Investments;

/// <summary>
/// Ciclo de una inversión (RF-13 a RF-16):
/// Reservada → Firmada → Pagada. Si la reserva vence antes de pagar queda Vencida; si la pasarela
/// rechaza el pago, Rechazada. En esos dos casos el cupo vuelve a quedar libre.
/// Una inversión pagada termina Devuelta (la ronda cerró sin fondos, RF-17) o Liquidada (cobró al cierre, RF-25).
/// </summary>
public enum EstadoInversion { Reservada, Firmada, Pagada, Vencida, Rechazada, Devuelta, Liquidada }

/// <summary>Se pidió algo que la inversión no permite en su estado actual (la API responde 409).</summary>
public class ReglaInversionException(string mensaje) : ReglaNegocioException(mensaje);

/// <summary>
/// Aporte de un inversionista a un proyecto publicado. Guarda la evidencia de la firma del contrato (RF-14)
/// y, al pagarse, la participación en Bs, kg y % con su constancia (RF-16). No se borra nunca.
/// </summary>
public class Inversion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; set; }
    public Guid InversionistaId { get; set; }
    public decimal MontoBs { get; set; }
    public EstadoInversion Estado { get; private set; } = EstadoInversion.Reservada;
    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset FechaLimiteReserva { get; set; }

    // RF-14: quién aceptó, cuándo y qué versión del contrato.
    public string? VersionContrato { get; private set; }
    public DateTimeOffset? FechaFirmaContrato { get; private set; }
    public string? CorreoFirmante { get; private set; }
    /// <summary>El texto exacto que firmó: aunque la plantilla o el proyecto cambien, queda la evidencia.</summary>
    public string? TextoContrato { get; private set; }

    // RF-15 y RF-16
    public string? ReferenciaPago { get; private set; }
    public DateTimeOffset? FechaPago { get; private set; }
    /// <summary>Provisional (sobre la meta) al pagar; definitiva (sobre lo recaudado) al cerrar la ronda.</summary>
    public decimal? ParticipacionPct { get; private set; }
    public bool ParticipacionDefinitiva { get; private set; }
    /// <summary>Solo en engorde: los kg de ganado que corresponden a la participación.</summary>
    public decimal? ParticipacionKg { get; private set; }
    public string? CodigoConstancia { get; private set; }

    /// <summary>
    /// Crea la reserva (RF-13), que vence a los <paramref name="minutosReserva"/> minutos (30 en appsettings → Plazos).
    /// Las validaciones de mínimo y cupo las hace quien llama.
    /// </summary>
    public static Inversion Reservar(Guid proyectoId, Guid inversionistaId, decimal montoBs, DateTimeOffset ahora, int minutosReserva) => new()
    {
        ProyectoId = proyectoId,
        InversionistaId = inversionistaId,
        MontoBs = montoBs,
        FechaCreacion = ahora,
        FechaLimiteReserva = ahora.AddMinutes(minutosReserva),
    };

    /// <summary>Ocupa cupo si ya está pagada o si la reserva sigue vigente (RF-13).</summary>
    public bool OcupaCupo(DateTimeOffset ahora) =>
        Estado is EstadoInversion.Pagada or EstadoInversion.Liquidada || (Estado is EstadoInversion.Reservada or EstadoInversion.Firmada && ahora < FechaLimiteReserva);

    /// <summary>¿Sigue en curso (reservada o firmada) pero ya pasó la hora límite?</summary>
    public bool EstaVencida(DateTimeOffset ahora) =>
        Estado is EstadoInversion.Reservada or EstadoInversion.Firmada && ahora >= FechaLimiteReserva;

    /// <summary>La reserva venció sin pago: el cupo se libera.</summary>
    public void MarcarVencida()
    {
        if (Estado is not (EstadoInversion.Reservada or EstadoInversion.Firmada))
            throw new ReglaInversionException("Solo vence una reserva que todavía no se pagó.");
        Estado = EstadoInversion.Vencida;
    }

    /// <summary>RF-14: registra la aceptación del contrato y los riesgos. Sin esto no se habilita el pago.</summary>
    public void FirmarContrato(string version, string texto, string correo, DateTimeOffset ahora)
    {
        ValidarVigencia(ahora);
        if (Estado != EstadoInversion.Reservada)
            throw new ReglaInversionException("El contrato de esta inversión ya está firmado.");
        Estado = EstadoInversion.Firmada;
        VersionContrato = version;
        TextoContrato = texto;
        CorreoFirmante = correo;
        FechaFirmaContrato = ahora;
    }

    /// <summary>RF-15: genera (una sola vez) la referencia del cobro que va dentro del QR.</summary>
    public string GenerarReferenciaPago(DateTimeOffset ahora)
    {
        ValidarVigencia(ahora);
        if (Estado != EstadoInversion.Firmada)
            throw new ReglaInversionException("Primero acepta el contrato y los riesgos; sin eso no se habilita el pago.");
        return ReferenciaPago ??= $"BOV-{Id.ToString("N")[..10].ToUpperInvariant()}";
    }

    /// <summary>RF-15 y RF-16: la pasarela confirmó el pago. Se calcula la participación y se emite la constancia.</summary>
    public void ConfirmarPago(ProyectoGanadero proyecto, DateTimeOffset ahora)
    {
        ValidarVigencia(ahora);
        if (Estado != EstadoInversion.Firmada || ReferenciaPago is null)
            throw new ReglaInversionException("Esta inversión no tiene un pago pendiente.");

        Estado = EstadoInversion.Pagada;
        FechaPago = ahora;
        AsignarParticipacion(proyecto, proyecto.MontoRequeridoBs);
        CodigoConstancia = $"CP-{ahora:yyyyMMdd}-{Id.ToString("N")[..6].ToUpperInvariant()}";
    }

    /// <summary>RF-15: la pasarela rechazó el pago. El cupo se libera.</summary>
    public void RechazarPago()
    {
        if (Estado != EstadoInversion.Firmada)
            throw new ReglaInversionException("Esta inversión no tiene un pago pendiente.");
        Estado = EstadoInversion.Rechazada;
    }

    /// <summary>RF-17: la ronda cerró financiada. El % se calcula sobre lo recaudado, así todos los % suman 100.</summary>
    public void FijarParticipacionDefinitiva(ProyectoGanadero proyecto, decimal recaudadoBs)
    {
        ValidarPagada();
        AsignarParticipacion(proyecto, recaudadoBs);
        ParticipacionDefinitiva = true;
    }

    /// <summary>RF-17: la ronda cerró sin fondos y el aporte vuelve completo.</summary>
    public void MarcarDevuelta()
    {
        ValidarPagada();
        Estado = EstadoInversion.Devuelta;
    }

    /// <summary>RF-25: el inversionista cobró su parte de la liquidación.</summary>
    public void MarcarLiquidada()
    {
        ValidarPagada();
        Estado = EstadoInversion.Liquidada;
    }

    private void AsignarParticipacion(ProyectoGanadero proyecto, decimal totalBs)
    {
        ParticipacionPct = Math.Round(MontoBs / totalBs * 100, 4);
        if (proyecto is ProyectoEngorde engorde)
            ParticipacionKg = Math.Round(MontoBs / totalBs * engorde.CantidadAnimales * engorde.PesoInicialKg, 2);
    }

    private void ValidarPagada()
    {
        if (Estado != EstadoInversion.Pagada) throw new ReglaInversionException("Solo se puede con una inversión pagada.");
    }

    private void ValidarVigencia(DateTimeOffset ahora)
    {
        if (EstaVencida(ahora))
            throw new ReservaVencidaException();
    }
}

/// <summary>La reserva ya venció: quien llama la marca como vencida, libera el cupo y avisa (RF-15).</summary>
public class ReservaVencidaException() : ReglaInversionException(ReservaVencidaException.Mensaje)
{
    public const string Mensaje = "Tu reserva venció y el cupo se liberó. Puedes volver a reservar si todavía hay cupo.";
}
