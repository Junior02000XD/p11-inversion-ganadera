using P11.Api.Models.Projects;

namespace P11.Api.Models.Investments;

/// <summary>
/// Texto del contrato que el inversionista acepta con un código OTP (RF-14). La versión queda guardada en
/// la inversión: si el texto cambia, se sube la versión y se sabe qué aceptó cada uno.
/// </summary>
public static class PlantillaContrato
{
    public const string Version = "2.0 (2026-12)";

    public static string GenerarTexto(ProyectoGanadero proyecto, decimal montoBs) =>
        $"""
        BOVIUM — CONTRATO DE PARTICIPACIÓN EN PROYECTO GANADERO — versión {Version}

        1. El inversionista aporta {FormatoBolivia.FormatearBolivianos(montoBs)} al proyecto «{proyecto.Nombre}» ({proyecto.Ubicacion}), con un plazo estimado de {proyecto.PlazoMeses} meses.
        2. A cambio recibe una participación proporcional a su aporte. Es provisional, sobre la meta de {FormatoBolivia.FormatearBolivianos(proyecto.MontoRequeridoBs)}, hasta que cierra la ronda; en ese momento queda definitiva, sobre lo recaudado.
        3. Al cierre, la utilidad es: ingresos − costos − pérdidas − comisión de la plataforma ({FormatoBolivia.FormatearNumero(proyecto.ComisionPct ?? 0)} % de la ganancia). De esa utilidad, el {FormatoBolivia.FormatearNumero(proyecto.ParticipacionProductorPct)} % es del productor y el resto se reparte entre los inversionistas según su participación, además de su capital.
        4. La rentabilidad NO está garantizada. Los escenarios del simulador son estimaciones. Si hay pérdida, no hay comisión ni parte del productor, y el capital que se devuelve puede ser menor al aporte.
        5. Riesgos declarados por el equipo técnico: {proyecto.Riesgos}
        6. Si la ronda no alcanza el financiamiento mínimo ({FormatoBolivia.FormatearBolivianos(proyecto.FinanciamientoMinimoBs)}), el aporte se devuelve completo.
        """;
}
