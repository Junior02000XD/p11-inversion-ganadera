using P11.Api.Models.Settlements;

namespace P11.Tests.Patterns;

/// <summary>Strategy (RF-23): la regla de reparto se cambia sin tocar el cálculo de la liquidación.</summary>
public class StrategyTests
{
    private static CalculoLiquidacion Calculo(decimal ingresos, IReglaReparto? regla = null) =>
        new(new ConceptoSimple("Ingresos", ingresos), new ConceptoSimple("Costos", 240_000), new ConceptoSimple("Pérdidas", 2_000), 5, 30, regla);

    // Solo para la prueba: el productor cobra un monto fijo en lugar de un porcentaje.
    private class ProductorMontoFijo(decimal montoBs) : IReglaReparto
    {
        public RepartoUtilidad Repartir(decimal utilidadNetaBs, decimal participacionProductorPct) => new(montoBs, utilidadNetaBs - montoBs);
    }

    [Fact]
    public void La_regla_vigente_da_al_productor_su_porcentaje_de_la_utilidad()
    {
        Assert.Equal(new RepartoUtilidad(13_680, 31_920), Calculo(290_000).Reparto);
    }

    [Fact]
    public void Otra_regla_cambia_el_reparto_sin_cambiar_la_utilidad()
    {
        var calculo = Calculo(290_000, new ProductorMontoFijo(20_000));
        Assert.Equal(45_600, calculo.UtilidadNetaBs);
        Assert.Equal(new RepartoUtilidad(20_000, 25_600), calculo.Reparto);
    }

    [Fact]
    public void Con_perdida_no_hay_comision_ni_parte_del_productor_y_baja_el_capital()
    {
        var calculo = Calculo(200_000);
        Assert.Equal(0, calculo.ComisionBs);
        Assert.Equal(new RepartoUtilidad(0, -42_000), calculo.Reparto);
        Assert.Equal(198_000, calculo.RepartirEntre([(Guid.NewGuid(), 240_000)])[0].TotalBs);
    }

    [Fact]
    public void Un_porcentaje_imposible_se_rechaza() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => RepartoConProductor.Instancia.Repartir(1_000, 130));
}
