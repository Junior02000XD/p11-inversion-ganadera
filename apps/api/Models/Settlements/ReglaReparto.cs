namespace P11.Api.Models.Settlements;

/// <summary>Cómo queda repartida la utilidad neta entre el productor y el conjunto de inversionistas.</summary>
public record RepartoUtilidad(decimal ProductorBs, decimal InversionistasBs);

/// <summary>
/// Strategy (GoF): cómo se reparte la utilidad neta de un proyecto (RF-23). El ERS deja abierto el esquema
/// («debe salir de un modelo financiero validado»): otra regla es otra clase y <see cref="CalculoLiquidacion"/> no cambia.
/// La usan la liquidación y el simulador, así lo que se promete y lo que se paga salen de la misma cuenta.
/// </summary>
public interface IReglaReparto
{
    RepartoUtilidad Repartir(decimal utilidadNetaBs, decimal participacionProductorPct);
}

/// <summary>
/// Regla vigente: si hay utilidad, el productor recibe el % que propuso en su ficha y los inversionistas el resto.
/// Si hay pérdida, el productor no cobra y la pérdida la absorbe el capital de los inversionistas.
/// </summary>
public sealed class RepartoConProductor : IReglaReparto
{
    public static readonly RepartoConProductor Instancia = new();

    public RepartoUtilidad Repartir(decimal utilidadNetaBs, decimal participacionProductorPct)
    {
        if (participacionProductorPct is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(participacionProductorPct));
        var productor = utilidadNetaBs > 0 ? Math.Round(utilidadNetaBs * participacionProductorPct / 100, 2) : 0;
        return new RepartoUtilidad(productor, utilidadNetaBs - productor);
    }
}
