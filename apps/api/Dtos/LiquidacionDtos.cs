using System.ComponentModel.DataAnnotations;
using P11.Api.Models.Finance;
using P11.Api.Models.Operations;
using P11.Api.Models.Settlements;

namespace P11.Api.Dtos;

// Ventas, gastos, liquidación, pagos, reclamos y expediente (RF-22 a RF-25, RNF-09).

// ---- Entrada ----

public class VentaRequest
{
    [Required(ErrorMessage = "Indica qué se vendió.")]
    public TipoVenta? Tipo { get; set; }

    [Required(ErrorMessage = "Indica la fecha.")]
    public DateOnly? Fecha { get; set; }

    [Required(ErrorMessage = "Indica el comprador."), StringLength(150)]
    public string Comprador { get; set; } = "";

    [Range(0.01, 100_000_000, ErrorMessage = "Indica la cantidad (cabezas o litros).")]
    public decimal Cantidad { get; set; }

    [Range(0.01, 1_000_000_000, ErrorMessage = "Indica el monto de la factura.")]
    public decimal MontoBs { get; set; }

    [Required(ErrorMessage = "Indica el número de factura."), StringLength(40)]
    public string NumeroFactura { get; set; } = "";

    public IFormFile? Factura { get; set; }
}

public class GastoRequest
{
    [Required(ErrorMessage = "Indica la categoría.")]
    public CategoriaGasto? Categoria { get; set; }

    [Required(ErrorMessage = "Indica la fecha.")]
    public DateOnly? Fecha { get; set; }

    [Required(ErrorMessage = "Describe el gasto."), StringLength(200)]
    public string Descripcion { get; set; } = "";

    [Range(0.01, 1_000_000_000, ErrorMessage = "Indica el monto.")]
    public decimal MontoBs { get; set; }

    public IFormFile? Comprobante { get; set; }
}

public class CodigoRequest
{
    [Required(ErrorMessage = "Ingresa el código que te enviamos.")]
    public string Codigo { get; set; } = "";
}

/// <summary>RF-24 y RF-25: conformidad con OTP y la cuenta donde cobrar.</summary>
public class ConformidadRequest : CodigoRequest
{
    [Required(ErrorMessage = "Indica el banco."), StringLength(80)]
    public string Banco { get; set; } = "";

    [Required(ErrorMessage = "Indica el número de cuenta."), RegularExpression(@"^\d{6,20}$", ErrorMessage = "El número de cuenta lleva entre 6 y 20 dígitos.")]
    public string NumeroCuenta { get; set; } = "";
}

// ---- Salida ----

public record VentaDto(Guid Id, TipoVenta Tipo, DateOnly Fecha, string Comprador, decimal Cantidad, decimal MontoBs, string NumeroFactura,
    Guid FacturaId, DateTimeOffset? FechaAnulacion, string? MotivoAnulacion)
{
    public static VentaDto CrearDesde(VentaProyecto v) => new(v.Id, v.Tipo, v.Fecha, v.Comprador, v.Cantidad, v.MontoBs, v.NumeroFactura, v.FacturaId, v.FechaAnulacion, v.MotivoAnulacion);
}

public record GastoDto(Guid Id, CategoriaGasto Categoria, DateOnly Fecha, string Descripcion, decimal MontoBs, Guid ComprobanteId,
    DateTimeOffset? FechaAnulacion, string? MotivoAnulacion)
{
    public static GastoDto CrearDesde(GastoProyecto g) => new(g.Id, g.Categoria, g.Fecha, g.Descripcion, g.MontoBs, g.ComprobanteId, g.FechaAnulacion, g.MotivoAnulacion);
}

/// <summary>Las cuentas del proyecto mientras se ejecuta. PendienteParaVender dice qué falta para cerrar el ciclo.</summary>
public record CuentasDto(ProyectoResumenDto Proyecto, decimal SaldoBs, ExistenciasGanado Existencias, string? PendienteParaVender, string? Observaciones,
    IReadOnlyList<VentaDto> Ventas, IReadOnlyList<GastoDto> Gastos);

/// <summary>El cálculo paso a paso (RF-23). No se guarda: se arma con los registros.</summary>
public record CalculoDto(IReadOnlyList<LineaDetalle> Detalle, decimal IngresosBs, decimal CostosBs, decimal PerdidasBs, decimal UtilidadBrutaBs,
    decimal ComisionPct, decimal ComisionBs, decimal UtilidadNetaBs, decimal ParticipacionProductorPct, decimal ParteProductorBs, decimal ParteInversionistasBs);

public record ReclamoLiquidacionDto(Guid Id, string Motivo, DateTimeOffset FechaReclamo, EstadoReclamoLiquidacion Estado, string? Respuesta, DateTimeOffset? FechaRespuesta);

public record PagoDto(Guid Id, Guid InversionId, string Inversionista, decimal CapitalBs, decimal UtilidadBs, decimal MontoBs, EstadoPagoLiquidacion Estado,
    string? Banco, string? NumeroCuenta, string? MotivoFallo, string? CodigoConstancia, DateTimeOffset? FechaPago, IReadOnlyList<ReclamoLiquidacionDto> Reclamos);

/// <summary>Una liquidación guardada. Cada inversionista recibe solo su propio pago; el analista, todos.</summary>
public record LiquidacionDto(Guid Id, Guid ProyectoId, string Proyecto, int Version, EstadoLiquidacion Estado, decimal CapitalAportadoBs,
    decimal IngresosBs, decimal CostosBs, decimal PerdidasBs, decimal ComisionBs, decimal UtilidadNetaBs, decimal ParteProductorBs, decimal TotalInversionistasBs,
    DateTimeOffset FechaCalculo, DateTimeOffset? FechaAprobacion, DateTimeOffset? FechaLimiteReclamo, DateTimeOffset? FechaFirme, DateTimeOffset? FechaPago,
    CalculoDto? Calculo, IReadOnlyList<PagoDto> Pagos);

/// <summary>Lo que ve el analista en «Liquidar proyecto»: los proyectos vendidos o en liquidación.</summary>
public record ProyectoPorLiquidarDto(ProyectoResumenDto Proyecto, LiquidacionDto? Vigente, CalculoDto Calculo);

public record MovimientoDto(DateTimeOffset Fecha, TipoMovimiento Tipo, decimal MontoBs, decimal MontoConSigno, string Descripcion, string? Referencia);

/// <summary>RNF-09: entradas, salidas y saldo de un proyecto.</summary>
public record ConciliacionDto(decimal EntradasBs, decimal SalidasBs, decimal SaldoBs, IReadOnlyList<MovimientoDto> Movimientos);
