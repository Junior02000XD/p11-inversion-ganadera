using P11.Api.Models.Settlements;

namespace P11.Tests.Patterns;

/// <summary>Composite (RF-23): montos sueltos y grupos de conceptos se suman y se recorren igual.</summary>
public class CompositeTests
{
    private static CalculoLiquidacion Ejemplo()
    {
        var ingresos = new GrupoConceptos("Ingresos").Agregar("Venta de ganado", 290_000);
        var sanidad = new GrupoConceptos("Sanidad").Agregar("Vacunas", 4_000).Agregar("Veterinario", 6_000);
        var costos = new GrupoConceptos("Costos").Agregar("Compra de ganado", 170_000).Agregar(sanidad).Agregar("Alimentación", 60_000);
        var perdidas = new GrupoConceptos("Pérdidas").Agregar("Mortalidad", 2_000);
        return new CalculoLiquidacion(ingresos, costos, perdidas, comisionPct: 5, participacionProductorPct: 30);
    }

    [Fact]
    public void Un_grupo_suma_tambien_los_grupos_que_contiene() => Assert.Equal(240_000, Ejemplo().Costos.TotalBs);

    [Fact]
    public void La_utilidad_es_ingresos_menos_costos_perdidas_y_comision()
    {
        Assert.Equal(48_000, Ejemplo().UtilidadBrutaBs);
        Assert.Equal(2_400, Ejemplo().ComisionBs);
        Assert.Equal(45_600, Ejemplo().UtilidadNetaBs);
    }

    [Fact]
    public void El_detalle_respeta_la_jerarquia()
    {
        var detalle = Ejemplo().Detalle().ToList();

        Assert.Contains(new LineaDetalle(0, "Costos", 240_000), detalle);
        Assert.Contains(new LineaDetalle(1, "Sanidad", 10_000), detalle);
        Assert.Contains(new LineaDetalle(2, "Vacunas", 4_000), detalle);
        Assert.Contains(new LineaDetalle(0, "Pérdidas", 2_000), detalle);
    }

    [Fact]
    public void Cada_inversionista_recibe_su_capital_mas_su_parte_de_la_utilidad()
    {
        // Aportó 2.400 de 240.000 (1 %): le toca el 1 % de los 31.920 de los inversionistas.
        var partes = Ejemplo().RepartirEntre([(Guid.NewGuid(), 237_600), (Guid.NewGuid(), 2_400)]);
        Assert.Equal(2_719.20m, partes[1].TotalBs);
    }

    [Fact]
    public void Los_centavos_del_redondeo_no_se_pierden()
    {
        var partes = Ejemplo().RepartirEntre([(Guid.NewGuid(), 1), (Guid.NewGuid(), 1), (Guid.NewGuid(), 1)]);
        Assert.Equal(31_920, partes.Sum(p => p.UtilidadBs));
        var tercios = new CalculoLiquidacion(new ConceptoSimple("Ingresos", 100), new ConceptoSimple("Costos", 0), new ConceptoSimple("Pérdidas", 0), 0, 0)
            .RepartirEntre([(Guid.NewGuid(), 1), (Guid.NewGuid(), 1), (Guid.NewGuid(), 1)]);
        Assert.Equal(100, tercios.Sum(p => p.UtilidadBs));
    }

    [Fact]
    public void Rechaza_montos_negativos() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConceptoSimple("Ajuste", -1));
}
