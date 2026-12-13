namespace P11.Api.Models.Projects.States;

/// <summary>Se pidió una operación que el estado actual del proyecto no permite (la API responde 409).</summary>
public class TransicionInvalidaException(string mensaje) : ReglaNegocioException(mensaje);

/// <summary>
/// Patrón State (GoF) para el ciclo de vida del proyecto (diagrama de estados EST-3).
/// Cada estado decide qué operaciones admite y a qué estado pasa; lo que no admite lanza
/// <see cref="TransicionInvalidaException"/>. La base de datos sigue guardando el enum
/// <see cref="EstadoProyecto"/>: el objeto estado se obtiene de ese valor con <see cref="ObtenerPorValor"/>.
/// Los estados no tienen datos propios, así que hay una sola instancia de cada uno.
/// </summary>
public abstract class EstadoFicha
{
    public abstract EstadoProyecto Valor { get; }

    /// <summary>Cómo se nombra el estado en una frase: «Un proyecto {Descripcion} no se puede…».</summary>
    protected abstract string Descripcion { get; }

    /// <summary>El estado en palabras, para los mensajes.</summary>
    public string Nombre => Descripcion;

    /// <summary>RF-07/RF-09: el productor solo corrige la ficha mientras está en borrador.</summary>
    public virtual bool PuedeEditarse => false;

    /// <summary>Solo un borrador se puede eliminar: lo que ya pasó por evaluación queda en la bitácora (RNF-03).</summary>
    public virtual bool PuedeEliminarse => false;

    /// <summary>Productor o administrador: corregir la ficha (PUT). Solo en borrador, también tras una observación.</summary>
    public void ValidarEdicion()
    {
        if (!PuedeEditarse) throw CrearErrorTransicion("editar");
    }

    /// <summary>Productor o administrador: eliminar la ficha (DELETE). Solo en borrador.</summary>
    public void ValidarEliminacion()
    {
        if (!PuedeEliminarse) throw CrearErrorTransicion("eliminar");
    }

    /// <summary>Productor: Borrador → En revisión técnica.</summary>
    public virtual EstadoFicha EnviarARevision() => throw CrearErrorTransicion("enviar a evaluación");

    /// <summary>Analista (RF-09): vuelve al productor con observaciones.</summary>
    public virtual EstadoFicha Observar() => throw CrearErrorTransicion("observar");

    /// <summary>Analista (RF-09): queda rechazado con su motivo y no se publica.</summary>
    public virtual EstadoFicha Rechazar() => throw CrearErrorTransicion("rechazar");

    /// <summary>Analista (RF-10): pasa al catálogo y empieza a recibir inversiones.</summary>
    public virtual EstadoFicha AprobarYPublicar() => throw CrearErrorTransicion("aprobar ni publicar");

    /// <summary>RF-17: al pagarse la meta, en la fecha de cierre o cuando el Administrador lo adelanta. Financiada → compra; sin el mínimo → sin fondos.</summary>
    public virtual EstadoFicha CerrarRonda(bool financiada) => throw CrearErrorTransicion("cerrar como ronda");

    /// <summary>Analista: todo el ganado llegó al predio.</summary>
    public virtual EstadoFicha IniciarEjecucion() => throw CrearErrorTransicion("poner en ejecución");

    /// <summary>Productor: terminó de vender.</summary>
    public virtual EstadoFicha DeclararVendido() => throw CrearErrorTransicion("declarar vendido");

    /// <summary>Analista: calcula la liquidación (RF-23).</summary>
    public virtual EstadoFicha IniciarLiquidacion() => throw CrearErrorTransicion("liquidar");

    /// <summary>Analista: devuelve las cuentas al productor, por una observación o por un reclamo procedente (RF-24).</summary>
    public virtual EstadoFicha ReabrirEjecucion() => throw CrearErrorTransicion("reabrir");

    /// <summary>Sistema: todos los inversionistas cobraron (RF-25).</summary>
    public virtual EstadoFicha FinalizarLiquidacion() => throw CrearErrorTransicion("dar por liquidado");

    private TransicionInvalidaException CrearErrorTransicion(string accion) =>
        new($"Un proyecto {Descripcion} no se puede {accion}.");

    public static EstadoFicha ObtenerPorValor(EstadoProyecto valor) => valor switch
    {
        EstadoProyecto.Borrador => EnBorrador.Instancia,
        EstadoProyecto.EnRevision => EnRevisionTecnica.Instancia,
        EstadoProyecto.Rechazado => Rechazado.Instancia,
        EstadoProyecto.EnFinanciamiento => EnFinanciamiento.Instancia,
        EstadoProyecto.CerradoSinFondos => CerradoSinFondos.Instancia,
        EstadoProyecto.EnCompraYTraslado => EnCompraYTraslado.Instancia,
        EstadoProyecto.EnEjecucion => EnEjecucion.Instancia,
        EstadoProyecto.Vendido => Vendido.Instancia,
        EstadoProyecto.EnLiquidacion => EnLiquidacion.Instancia,
        EstadoProyecto.Liquidado => Liquidado.Instancia,
        _ => throw new ArgumentOutOfRangeException(nameof(valor), valor, "Estado sin clase asociada."),
    };
}

public sealed class EnBorrador : EstadoFicha
{
    public static readonly EnBorrador Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.Borrador;
    protected override string Descripcion => "en borrador";
    public override bool PuedeEditarse => true;
    public override bool PuedeEliminarse => true;
    public override EstadoFicha EnviarARevision() => EnRevisionTecnica.Instancia;
}

public sealed class EnRevisionTecnica : EstadoFicha
{
    public static readonly EnRevisionTecnica Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.EnRevision;
    protected override string Descripcion => "en revisión técnica";
    public override EstadoFicha Observar() => EnBorrador.Instancia;
    public override EstadoFicha Rechazar() => Rechazado.Instancia;
    public override EstadoFicha AprobarYPublicar() => EnFinanciamiento.Instancia;
}

/// <summary>Estado final: el motivo queda guardado y el proyecto no se publica (RF-09).</summary>
public sealed class Rechazado : EstadoFicha
{
    public static readonly Rechazado Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.Rechazado;
    protected override string Descripcion => "rechazado";
}

/// <summary>Publicado y recibiendo inversiones hasta que cierre la ronda (RF-17).</summary>
public sealed class EnFinanciamiento : EstadoFicha
{
    public static readonly EnFinanciamiento Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.EnFinanciamiento;
    protected override string Descripcion => "en financiamiento";
    public override EstadoFicha CerrarRonda(bool financiada) => financiada ? EnCompraYTraslado.Instancia : CerradoSinFondos.Instancia;
}

/// <summary>Estado final: no llegó al financiamiento mínimo y los aportes se devolvieron (RF-17).</summary>
public sealed class CerradoSinFondos : EstadoFicha
{
    public static readonly CerradoSinFondos Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.CerradoSinFondos;
    protected override string Descripcion => "cerrado sin fondos";
}

/// <summary>Se compra el ganado con lo recaudado y se traslada con su guía GMA (RNF-11).</summary>
public sealed class EnCompraYTraslado : EstadoFicha
{
    public static readonly EnCompraYTraslado Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.EnCompraYTraslado;
    protected override string Descripcion => "en compra y traslado";
    public override EstadoFicha IniciarEjecucion() => EnEjecucion.Instancia;
}

/// <summary>El ganado está en el predio: avances, incidencias, gastos y ventas.</summary>
public sealed class EnEjecucion : EstadoFicha
{
    public static readonly EnEjecucion Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.EnEjecucion;
    protected override string Descripcion => "en ejecución";
    public override EstadoFicha DeclararVendido() => Vendido.Instancia;
}

/// <summary>El productor cerró el ciclo y entregó las cuentas; falta calcular la liquidación.</summary>
public sealed class Vendido : EstadoFicha
{
    public static readonly Vendido Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.Vendido;
    protected override string Descripcion => "vendido";
    public override EstadoFicha IniciarLiquidacion() => EnLiquidacion.Instancia;
    public override EstadoFicha ReabrirEjecucion() => EnEjecucion.Instancia;
}

/// <summary>La liquidación está calculada: aprobación, conformidades, reclamos y pagos (RF-23 a RF-25).</summary>
public sealed class EnLiquidacion : EstadoFicha
{
    public static readonly EnLiquidacion Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.EnLiquidacion;
    protected override string Descripcion => "en liquidación";
    public override EstadoFicha ReabrirEjecucion() => EnEjecucion.Instancia;
    public override EstadoFicha FinalizarLiquidacion() => Liquidado.Instancia;
}

/// <summary>Estado final: todos cobraron y el saldo del proyecto es cero (RNF-09).</summary>
public sealed class Liquidado : EstadoFicha
{
    public static readonly Liquidado Instancia = new();
    public override EstadoProyecto Valor => EstadoProyecto.Liquidado;
    protected override string Descripcion => "liquidado";
}
