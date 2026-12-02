namespace P11.Api.Models.Finance;

/// <summary>Por qué entra o sale dinero de un proyecto.</summary>
public enum TipoMovimiento
{
    // Entradas
    Aporte, Venta, Indemnizacion, AnulacionGasto,
    // Salidas
    Devolucion, CompraGanado, Gasto, GastoIncidencia, AnulacionVenta, ComisionPlataforma, PagoProductor, PagoInversionista
}

/// <summary>
/// Libro de dinero del proyecto (RNF-09): cada boliviano que entra o sale es una fila ligada a un proyecto
/// y, si corresponde, a la inversión (su contrato). Solo se agregan filas: una corrección es otro movimiento
/// de anulación (RNF-03). El saldo no se guarda, se calcula; en un proyecto liquidado tiene que dar cero.
/// </summary>
public class MovimientoDinero
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; init; }
    public Guid? InversionId { get; init; }
    public TipoMovimiento Tipo { get; init; }
    public decimal MontoBs { get; init; }
    public DateTimeOffset Fecha { get; init; }
    public string Descripcion { get; init; } = "";
    /// <summary>Código de la pasarela, número de factura o de constancia.</summary>
    public string? Referencia { get; init; }

    public bool EsEntrada => Tipo is TipoMovimiento.Aporte or TipoMovimiento.Venta or TipoMovimiento.Indemnizacion or TipoMovimiento.AnulacionGasto;

    /// <summary>Con signo: positivo si entra, negativo si sale.</summary>
    public decimal MontoConSigno => EsEntrada ? MontoBs : -MontoBs;

    public static MovimientoDinero Registrar(Guid proyectoId, TipoMovimiento tipo, decimal montoBs, DateTimeOffset fecha,
        string descripcion, string? referencia = null, Guid? inversionId = null)
    {
        if (montoBs <= 0) throw new ReglaNegocioException("Un movimiento de dinero debe ser mayor a 0.");
        return new MovimientoDinero
        {
            ProyectoId = proyectoId, Tipo = tipo, MontoBs = montoBs, Fecha = fecha,
            Descripcion = descripcion, Referencia = referencia, InversionId = inversionId,
        };
    }
}
