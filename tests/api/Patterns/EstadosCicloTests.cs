using P11.Api.Models;
using P11.Api.Models.Projects;
using P11.Api.Models.Projects.States;

namespace P11.Tests.Patterns;

public class EstadosCicloTests
{
    [Fact]
    public void En_compra_y_traslado_puede_iniciar_ejecucion_pero_no_declarar_vendido()
    {
        var proyecto = EnCompra();

        Assert.Throws<TransicionInvalidaException>(proyecto.DeclararVendido);
        Assert.Equal(EstadoProyecto.EnCompraYTraslado, proyecto.Estado);

        proyecto.IniciarEjecucion();
        Assert.Equal(EstadoProyecto.EnEjecucion, proyecto.Estado);
    }

    [Fact]
    public void En_ejecucion_puede_declarar_vendido_pero_no_liquidar_directamente()
    {
        var proyecto = EnCompra();
        proyecto.IniciarEjecucion();

        Assert.Throws<TransicionInvalidaException>(proyecto.IniciarLiquidacion);
        Assert.Equal(EstadoProyecto.EnEjecucion, proyecto.Estado);

        proyecto.DeclararVendido();
        Assert.Equal(EstadoProyecto.Vendido, proyecto.Estado);
    }

    [Fact]
    public void Vendido_puede_iniciar_liquidacion_pero_no_finalizarla()
    {
        var proyecto = EnVentaCerrada();

        Assert.Throws<TransicionInvalidaException>(proyecto.FinalizarLiquidacion);
        Assert.Equal(EstadoProyecto.Vendido, proyecto.Estado);

        proyecto.IniciarLiquidacion();
        Assert.Equal(EstadoProyecto.EnLiquidacion, proyecto.Estado);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Puede_reabrirse_la_ejecucion_desde_vendido_o_en_liquidacion(bool liquidacionIniciada)
    {
        var proyecto = EnVentaCerrada();
        if (liquidacionIniciada)
            proyecto.IniciarLiquidacion();

        proyecto.ReabrirEjecucion();
        Assert.Equal(EstadoProyecto.EnEjecucion, proyecto.Estado);
    }

    [Fact]
    public void En_liquidacion_puede_finalizar_pero_no_declarar_vendido_de_nuevo()
    {
        var proyecto = EnVentaCerrada();
        proyecto.IniciarLiquidacion();

        Assert.Throws<TransicionInvalidaException>(proyecto.DeclararVendido);
        Assert.Equal(EstadoProyecto.EnLiquidacion, proyecto.Estado);

        proyecto.FinalizarLiquidacion();
        Assert.Equal(EstadoProyecto.Liquidado, proyecto.Estado);
    }

    [Fact]
    public void Liquidado_es_final_y_no_puede_reabrirse()
    {
        var proyecto = EnVentaCerrada();
        proyecto.IniciarLiquidacion();
        proyecto.FinalizarLiquidacion();

        Assert.Throws<TransicionInvalidaException>(proyecto.ReabrirEjecucion);
        Assert.Equal(EstadoProyecto.Liquidado, proyecto.Estado);
    }

    private static ProyectoGanadero EnCompra()
    {
        var proyecto = Fichas.EnRevision();
        proyecto.AprobarYPublicar(Fichas.Publicacion, Fichas.Ahora, Fichas.DiasRonda, Fichas.ComisionPct);
        proyecto.CerrarRonda(proyecto.MontoRequeridoBs, Fichas.Ahora.AddDays(Fichas.DiasRonda));
        return proyecto;
    }

    private static ProyectoGanadero EnVentaCerrada()
    {
        var proyecto = EnCompra();
        proyecto.IniciarEjecucion();
        proyecto.DeclararVendido();
        return proyecto;
    }
}
