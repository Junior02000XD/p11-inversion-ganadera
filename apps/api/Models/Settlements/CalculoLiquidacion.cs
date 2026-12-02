namespace P11.Api.Models.Settlements;

/// <summary>Lo que le toca a un inversionista: su capital más su parte de la utilidad (negativa si hubo pérdida).</summary>
public record ParteInversionista(Guid InversionId, decimal CapitalBs, decimal UtilidadBs)
{
    public decimal TotalBs => CapitalBs + UtilidadBs;
}

/// <summary>
/// La cuenta de la liquidación (RF-23): utilidad neta = ingresos − costos − pérdidas − comisión.
/// No se guarda: se arma con las ventas, los gastos y las incidencias, y de acá sale la <see cref="Liquidacion"/>
/// que sí queda en la base. Ingresos y descuentos son conceptos (Composite); el reparto es una regla (Strategy).
/// </summary>
public class CalculoLiquidacion(
    ConceptoLiquidacion ingresos, ConceptoLiquidacion costos, ConceptoLiquidacion perdidas,
    decimal comisionPct, decimal participacionProductorPct, IReglaReparto? reglaReparto = null)
{
    public ConceptoLiquidacion Ingresos { get; } = ingresos;
    public ConceptoLiquidacion Costos { get; } = costos;
    public ConceptoLiquidacion Perdidas { get; } = perdidas;

    public decimal UtilidadBrutaBs => Ingresos.TotalBs - Costos.TotalBs - Perdidas.TotalBs;

    /// <summary>Comisión de éxito: solo si hubo ganancia.</summary>
    public decimal ComisionBs => UtilidadBrutaBs > 0 ? Math.Round(UtilidadBrutaBs * comisionPct / 100, 2) : 0;

    public decimal UtilidadNetaBs => UtilidadBrutaBs - ComisionBs;

    public RepartoUtilidad Reparto => (reglaReparto ?? RepartoConProductor.Instancia).Repartir(UtilidadNetaBs, participacionProductorPct);

    public IEnumerable<LineaDetalle> Detalle() =>
        Ingresos.Detalle().Concat(Costos.Detalle()).Concat(Perdidas.Detalle());

    /// <summary>
    /// Reparte entre los inversionistas en proporción a su aporte. Los centavos del redondeo van al aporte
    /// mayor, para que la suma sea exacta (RNF-09).
    /// </summary>
    public IReadOnlyList<ParteInversionista> RepartirEntre(IReadOnlyList<(Guid InversionId, decimal AporteBs)> aportes)
    {
        var total = aportes.Sum(a => a.AporteBs);
        if (total <= 0) throw new ArgumentOutOfRangeException(nameof(aportes), "No hay aportes entre los que repartir.");

        var utilidad = Reparto.InversionistasBs;
        var partes = aportes
            .OrderByDescending(a => a.AporteBs)
            .Select(a => new ParteInversionista(a.InversionId, a.AporteBs, Math.Round(utilidad * a.AporteBs / total, 2)))
            .ToList();
        var sobra = utilidad - partes.Sum(p => p.UtilidadBs);
        partes[0] = partes[0] with { UtilidadBs = partes[0].UtilidadBs + sobra };
        return partes;
    }
}
