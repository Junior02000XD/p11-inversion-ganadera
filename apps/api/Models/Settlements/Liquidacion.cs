namespace P11.Api.Models.Settlements;

/// <summary>
/// Calculada → Aprobada (empieza el plazo de reclamo) → Firme (se puede pagar) → Pagada.
/// Un reclamo la deja EnReclamo; si es procedente queda Reemplazada y se calcula otra versión (EST-5).
/// </summary>
public enum EstadoLiquidacion { Calculada, Aprobada, EnReclamo, Firme, Pagada, Reemplazada }

/// <summary>
/// El resultado económico del proyecto, guardado con sus totales el día que se calculó (RF-23).
/// El detalle (cada venta y cada gasto) no se copia: se lee de sus tablas.
/// </summary>
public class Liquidacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; private set; }
    /// <summary>1, 2, 3…: cada recálculo es una versión nueva y la anterior queda como evidencia.</summary>
    public int Version { get; private set; }
    public EstadoLiquidacion Estado { get; private set; } = EstadoLiquidacion.Calculada;

    public decimal CapitalAportadoBs { get; private set; }
    public decimal IngresosBs { get; private set; }
    public decimal CostosBs { get; private set; }
    public decimal PerdidasBs { get; private set; }
    public decimal ComisionBs { get; private set; }
    public decimal UtilidadNetaBs { get; private set; }
    public decimal ParteProductorBs { get; private set; }
    /// <summary>Capital más la parte de la utilidad de todos los inversionistas.</summary>
    public decimal TotalInversionistasBs { get; private set; }

    public DateTimeOffset FechaCalculo { get; private set; }
    public string CorreoCalculador { get; private set; } = "";
    public DateTimeOffset? FechaAprobacion { get; private set; }
    public string? CorreoAprobador { get; private set; }
    public DateTimeOffset? FechaLimiteReclamo { get; private set; }
    public DateTimeOffset? FechaFirme { get; private set; }
    public DateTimeOffset? FechaPago { get; private set; }
    public List<PagoLiquidacion> Pagos { get; } = [];

    public static Liquidacion Crear(Guid proyectoId, int version, CalculoLiquidacion calculo,
        IReadOnlyList<(Guid InversionId, decimal AporteBs)> aportes, string correo, DateTimeOffset ahora)
    {
        var capital = aportes.Sum(a => a.AporteBs);
        var reparto = calculo.Reparto;
        var liquidacion = new Liquidacion
        {
            ProyectoId = proyectoId,
            Version = version,
            CapitalAportadoBs = capital,
            IngresosBs = calculo.Ingresos.TotalBs,
            CostosBs = calculo.Costos.TotalBs,
            PerdidasBs = calculo.Perdidas.TotalBs,
            ComisionBs = calculo.ComisionBs,
            UtilidadNetaBs = calculo.UtilidadNetaBs,
            ParteProductorBs = reparto.ProductorBs,
            TotalInversionistasBs = capital + reparto.InversionistasBs,
            FechaCalculo = ahora,
            CorreoCalculador = correo,
        };
        foreach (var parte in calculo.RepartirEntre(aportes))
            liquidacion.Pagos.Add(new PagoLiquidacion
            {
                LiquidacionId = liquidacion.Id, InversionId = parte.InversionId,
                CapitalBs = parte.CapitalBs, UtilidadBs = parte.UtilidadBs,
            });
        return liquidacion;
    }

    /// <summary>RF-24: el analista aprueba (con OTP) y empieza a correr el plazo de reclamo.</summary>
    public void Aprobar(string correo, DateTimeOffset ahora, int diasReclamo)
    {
        if (Estado != EstadoLiquidacion.Calculada) throw new ReglaNegocioException("Solo se aprueba una liquidación calculada.");
        Estado = EstadoLiquidacion.Aprobada;
        CorreoAprobador = correo;
        FechaAprobacion = ahora;
        FechaLimiteReclamo = ahora.AddDays(diasReclamo);
    }

    /// <summary>RF-24: el inversionista reclama dentro del plazo. Mientras haya un reclamo abierto no se paga a nadie.</summary>
    public ReclamoLiquidacion RegistrarReclamo(PagoLiquidacion pago, string motivo, DateTimeOffset ahora)
    {
        if (Estado is not (EstadoLiquidacion.Aprobada or EstadoLiquidacion.EnReclamo))
            throw new ReglaNegocioException("Esta liquidación no admite reclamos: todavía no está aprobada o ya quedó firme.");
        if (ahora > FechaLimiteReclamo) throw new ReglaNegocioException("El plazo para reclamar ya terminó.");
        Estado = EstadoLiquidacion.EnReclamo;
        return pago.AbrirReclamo(motivo, ahora);
    }

    /// <summary>RF-24: el reclamo no corresponde; la liquidación sigue su curso.</summary>
    public void RechazarReclamo(PagoLiquidacion pago, string respuesta, string correo, DateTimeOffset ahora)
    {
        pago.ResponderReclamo(false, respuesta, correo, ahora);
        if (!Pagos.Any(p => p.TieneReclamoAbierto)) Estado = EstadoLiquidacion.Aprobada;
    }

    /// <summary>RF-24: el reclamo corresponde, o el analista encontró un error. Esta versión deja de valer.</summary>
    public void Reemplazar()
    {
        if (Estado is EstadoLiquidacion.Firme or EstadoLiquidacion.Pagada or EstadoLiquidacion.Reemplazada)
            throw new ReglaNegocioException("Esta liquidación ya quedó firme: no se puede recalcular.");
        Estado = EstadoLiquidacion.Reemplazada;
    }

    /// <summary>Firme = todos conformes, o plazo vencido, y ningún reclamo abierto. Devuelve true si cambió ahora.</summary>
    public bool MarcarFirmeSiCorresponde(DateTimeOffset ahora)
    {
        if (Estado != EstadoLiquidacion.Aprobada || Pagos.Any(p => p.TieneReclamoAbierto)) return false;
        var todosConformes = Pagos.All(p => p.Estado == EstadoPagoLiquidacion.Conforme);
        if (!todosConformes && ahora <= FechaLimiteReclamo) return false;
        Estado = EstadoLiquidacion.Firme;
        FechaFirme = ahora;
        return true;
    }

    /// <summary>RF-25: cobraron todos. Devuelve true si cambió ahora.</summary>
    public bool MarcarPagadaSiCorresponde(DateTimeOffset ahora)
    {
        if (Estado != EstadoLiquidacion.Firme || Pagos.Any(p => p.Estado != EstadoPagoLiquidacion.Pagado)) return false;
        Estado = EstadoLiquidacion.Pagada;
        FechaPago = ahora;
        return true;
    }
}

public enum EstadoPagoLiquidacion { Pendiente, Conforme, EnReclamo, Fallido, Pagado }

/// <summary>Lo que cobra un inversionista por una inversión (RF-25): capital más utilidad, en la cuenta que indicó.</summary>
public class PagoLiquidacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LiquidacionId { get; init; }
    public Guid InversionId { get; init; }
    public decimal CapitalBs { get; init; }
    /// <summary>Negativa si el proyecto perdió dinero.</summary>
    public decimal UtilidadBs { get; init; }
    public decimal MontoBs => CapitalBs + UtilidadBs;

    public EstadoPagoLiquidacion Estado { get; private set; } = EstadoPagoLiquidacion.Pendiente;
    public DateTimeOffset? FechaConformidad { get; private set; }
    public string? Banco { get; private set; }
    public string? NumeroCuenta { get; private set; }
    public string? MotivoFallo { get; private set; }
    public string? ReferenciaPago { get; private set; }
    public string? CodigoConstancia { get; private set; }
    public DateTimeOffset? FechaPago { get; private set; }
    public List<ReclamoLiquidacion> Reclamos { get; } = [];

    public bool TieneReclamoAbierto => Reclamos.Any(r => r.Estado == EstadoReclamoLiquidacion.Abierto);

    /// <summary>RF-24: está de acuerdo (con OTP) e indica la cuenta donde quiere cobrar. También sirve para corregir la cuenta.</summary>
    public void DarConformidad(string banco, string numeroCuenta, DateTimeOffset ahora)
    {
        if (Estado is not (EstadoPagoLiquidacion.Pendiente or EstadoPagoLiquidacion.Fallido))
            throw new ReglaNegocioException("Ya diste tu conformidad, o tienes un reclamo en curso.");
        Estado = EstadoPagoLiquidacion.Conforme;
        FechaConformidad = ahora;
        Banco = banco;
        NumeroCuenta = numeroCuenta;
        MotivoFallo = null;
    }

    public ReclamoLiquidacion AbrirReclamo(string motivo, DateTimeOffset ahora)
    {
        if (Estado != EstadoPagoLiquidacion.Pendiente) throw new ReglaNegocioException("Ya diste tu conformidad, o tienes un reclamo en curso.");
        Estado = EstadoPagoLiquidacion.EnReclamo;
        var reclamo = new ReclamoLiquidacion { PagoLiquidacionId = Id, Motivo = motivo, FechaReclamo = ahora };
        Reclamos.Add(reclamo);
        return reclamo;
    }

    public void ResponderReclamo(bool procedente, string respuesta, string correo, DateTimeOffset ahora)
    {
        var abierto = Reclamos.FirstOrDefault(r => r.Estado == EstadoReclamoLiquidacion.Abierto)
            ?? throw new ReglaNegocioException("No hay un reclamo abierto.");
        abierto.Responder(procedente, respuesta, correo, ahora);
        Estado = EstadoPagoLiquidacion.Pendiente;
    }

    public void MarcarPagado(string referencia, DateTimeOffset ahora)
    {
        Estado = EstadoPagoLiquidacion.Pagado;
        ReferenciaPago = referencia;
        CodigoConstancia = $"CL-{ahora:yyyyMMdd}-{Id.ToString("N")[..6].ToUpperInvariant()}";
        FechaPago = ahora;
    }

    public void MarcarFallido(string motivo)
    {
        Estado = EstadoPagoLiquidacion.Fallido;
        MotivoFallo = motivo;
    }
}

public enum EstadoReclamoLiquidacion { Abierto, Procedente, Improcedente }

/// <summary>Reclamo de un inversionista sobre su liquidación y la respuesta del analista (RF-24).</summary>
public class ReclamoLiquidacion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PagoLiquidacionId { get; init; }
    public string Motivo { get; init; } = "";
    public DateTimeOffset FechaReclamo { get; init; }
    public EstadoReclamoLiquidacion Estado { get; private set; } = EstadoReclamoLiquidacion.Abierto;
    public string? Respuesta { get; private set; }
    public string? CorreoAnalista { get; private set; }
    public DateTimeOffset? FechaRespuesta { get; private set; }

    public void Responder(bool procedente, string respuesta, string correo, DateTimeOffset ahora)
    {
        Estado = procedente ? EstadoReclamoLiquidacion.Procedente : EstadoReclamoLiquidacion.Improcedente;
        Respuesta = respuesta;
        CorreoAnalista = correo;
        FechaRespuesta = ahora;
    }
}
