using P11.Api.Configuration;
using P11.Api.Models;
using P11.Api.Models.Operations;

namespace P11.Api.Services.Operations;

/// <summary>Lo que hace falta para juzgar un avance: el nuevo, el anterior válido y las cabezas que debería haber.</summary>
public record ContextoAvance(AvanceProductivo Nuevo, AvanceProductivo? Anterior, int CabezasEsperadas, ReglasNegocioOptions Reglas)
{
    /// <summary>Días entre los dos controles, con un mínimo de uno.</summary>
    public decimal Dias => Anterior is null ? 1 : Math.Max(1, (decimal)(Nuevo.FechaMedicion - Anterior.FechaMedicion).TotalDays);
}

/// <summary>
/// Chain of Responsibility (RF-19): cada eslabón compara un dato del avance con el anterior. El primero que encuentra
/// algo fuera de rango responde el motivo y corta la cadena; el avance queda observado y pasa al analista.
/// </summary>
public abstract class ReglaAvance
{
    private ReglaAvance? _siguiente;

    public ReglaAvance EncadenarSiguiente(ReglaAvance siguiente)
    {
        _siguiente = siguiente;
        return siguiente;
    }

    public string? Revisar(ContextoAvance contexto) => ObtenerMotivo(contexto) ?? _siguiente?.Revisar(contexto);

    protected abstract string? ObtenerMotivo(ContextoAvance c);

    /// <summary>Arma la cadena completa.</summary>
    public static ReglaAvance CrearCadena()
    {
        var inicio = new FechaPosteriorAlAnterior();
        inicio.EncadenarSiguiente(new CabezasCoincidentes()).EncadenarSiguiente(new GananciaDiariaPlausible()).EncadenarSiguiente(new LitrosPlausibles());
        return inicio;
    }
}

public class FechaPosteriorAlAnterior : ReglaAvance
{
    protected override string? ObtenerMotivo(ContextoAvance c) =>
        c.Anterior is not null && c.Nuevo.FechaMedicion <= c.Anterior.FechaMedicion ? "La medición es anterior al último control registrado." : null;
}

/// <summary>Si faltan animales, tiene que haber una incidencia o una venta que lo explique.</summary>
public class CabezasCoincidentes : ReglaAvance
{
    protected override string? ObtenerMotivo(ContextoAvance c) =>
        c.Nuevo.CabezasVivas == c.CabezasEsperadas ? null
        : $"Se contaron {c.Nuevo.CabezasVivas} cabezas y deberían ser {c.CabezasEsperadas}: falta una incidencia o hay un error de conteo.";
}

public class GananciaDiariaPlausible : ReglaAvance
{
    protected override string? ObtenerMotivo(ContextoAvance c)
    {
        if (c.Nuevo.PesoPromedioKg is not { } peso || c.Anterior?.PesoPromedioKg is not { } anterior) return null;
        var diaria = (peso - anterior) / c.Dias;
        return diaria >= c.Reglas.GananciaDiariaMinimaKg && diaria <= c.Reglas.GananciaDiariaMaximaKg ? null
            : $"La ganancia de {FormatoBolivia.FormatearNumero(diaria)} kg por día está fuera de lo esperable " +
              $"(entre {FormatoBolivia.FormatearNumero(c.Reglas.GananciaDiariaMinimaKg)} y {FormatoBolivia.FormatearNumero(c.Reglas.GananciaDiariaMaximaKg)}).";
    }
}

public class LitrosPlausibles : ReglaAvance
{
    protected override string? ObtenerMotivo(ContextoAvance c)
    {
        if (c.Nuevo.LitrosPorDia is not { } litros || c.Anterior?.LitrosPorDia is not > 0) return null;
        var variacion = (litros - c.Anterior.LitrosPorDia.Value) / c.Anterior.LitrosPorDia.Value * 100;
        return Math.Abs(variacion) <= c.Reglas.VariacionLitrosPct ? null
            : $"La producción cambió {FormatoBolivia.FormatearNumero(variacion)} % desde el último control (se espera hasta ±{FormatoBolivia.FormatearNumero(c.Reglas.VariacionLitrosPct)} %).";
    }
}
