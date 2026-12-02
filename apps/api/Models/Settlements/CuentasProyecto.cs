namespace P11.Api.Models.Settlements;

public enum TipoVenta { Ganado, Leche }

/// <summary>
/// Una venta del proyecto, con su factura (RF-23). Engorde suele tener una o pocas; lechería, muchas de leche y al
/// final la del ganado. No se edita ni se borra: si está mal se anula con su motivo y se registra otra (RNF-03).
/// </summary>
public class VentaProyecto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; init; }
    public TipoVenta Tipo { get; init; }
    public DateOnly Fecha { get; init; }
    public string Comprador { get; init; } = "";
    /// <summary>Cabezas si es ganado; litros si es leche.</summary>
    public decimal Cantidad { get; init; }
    public decimal MontoBs { get; init; }
    public string NumeroFactura { get; init; } = "";
    public Guid FacturaId { get; init; }
    public string CorreoRegistrador { get; init; } = "";
    public DateTimeOffset FechaRegistro { get; init; }
    public DateTimeOffset? FechaAnulacion { get; private set; }
    public string? MotivoAnulacion { get; private set; }

    public void Anular(string motivo, DateTimeOffset ahora)
    {
        if (FechaAnulacion is not null) throw new ReglaNegocioException("Esa venta ya estaba anulada.");
        MotivoAnulacion = motivo;
        FechaAnulacion = ahora;
    }
}

public enum CategoriaGasto { Alimentacion, Sanidad, ManoDeObra, Transporte, Seguro, Otro }

/// <summary>Un gasto del ciclo con su comprobante (RF-23). Igual que la venta: se anula, no se edita.</summary>
public class GastoProyecto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; init; }
    public CategoriaGasto Categoria { get; init; }
    public DateOnly Fecha { get; init; }
    public string Descripcion { get; init; } = "";
    public decimal MontoBs { get; init; }
    public Guid ComprobanteId { get; init; }
    public string CorreoRegistrador { get; init; } = "";
    public DateTimeOffset FechaRegistro { get; init; }
    public DateTimeOffset? FechaAnulacion { get; private set; }
    public string? MotivoAnulacion { get; private set; }

    public void Anular(string motivo, DateTimeOffset ahora)
    {
        if (FechaAnulacion is not null) throw new ReglaNegocioException("Ese gasto ya estaba anulado.");
        MotivoAnulacion = motivo;
        FechaAnulacion = ahora;
    }
}
