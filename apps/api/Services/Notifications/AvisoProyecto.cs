using P11.Api.Models;

namespace P11.Api.Services.Notifications;

/// <summary>RF-09: aviso al productor sobre el estado de su proyecto.</summary>
public class AvisoProyecto(ICanalAviso canal, string proyecto, EstadoProyecto estado, EstadoProyecto anterior, string motivo) : Aviso(canal)
{
    protected override string Asunto => $"Tu proyecto «{proyecto}»: {Texto}";

    private string Texto => (anterior, estado) switch
    {
        (_, EstadoProyecto.EnRevision) => "en evaluación técnica",
        (EstadoProyecto.EnRevision, EstadoProyecto.Borrador) => "tiene observaciones",
        (_, EstadoProyecto.Rechazado) => "fue rechazado",
        (_, EstadoProyecto.EnFinanciamiento) => "fue publicado",
        (_, EstadoProyecto.EnCompraYTraslado) => "se financió",
        (_, EstadoProyecto.CerradoSinFondos) => "cerró sin fondos",
        (EstadoProyecto.EnCompraYTraslado, EstadoProyecto.EnEjecucion) => "en ejecución",
        (_, EstadoProyecto.EnEjecucion) => "cuentas con observaciones",
        (_, EstadoProyecto.EnLiquidacion) => "en liquidación",
        (_, EstadoProyecto.Liquidado) => "liquidado",
        _ => "cambió de estado",
    };

    protected override string Cuerpo => (anterior, estado) switch
    {
        (_, EstadoProyecto.EnRevision) => "Recibimos tu proyecto. Un analista va a revisar la ficha y los documentos.",
        (EstadoProyecto.EnRevision, EstadoProyecto.Borrador) =>
            $"El analista dejó observaciones. Corrige la ficha y vuelve a enviarla.\nObservaciones: {motivo}",
        (_, EstadoProyecto.Rechazado) => $"El proyecto no se va a publicar.\nMotivo: {motivo}",
        (_, EstadoProyecto.EnFinanciamiento) => "El proyecto ya está en el catálogo y puede recibir inversiones.",
        (_, EstadoProyecto.EnCompraYTraslado) => "La ronda alcanzó el financiamiento. Ahora se compra y traslada el ganado.",
        (_, EstadoProyecto.CerradoSinFondos) => "La ronda no llegó al financiamiento mínimo y se devolvieron los aportes.",
        (EstadoProyecto.EnCompraYTraslado, EstadoProyecto.EnEjecucion) => "El ganado llegó a tu predio. Desde hoy registra los avances, gastos e incidencias.",
        (_, EstadoProyecto.EnEjecucion) => $"Las cuentas volvieron para corregir.\nMotivo: {motivo}",
        (_, EstadoProyecto.Vendido) => "Recibimos tus cuentas. El analista va a calcular la liquidación.",
        (_, EstadoProyecto.EnLiquidacion) => "La liquidación está calculada y en revisión.",
        (_, EstadoProyecto.Liquidado) => "Todos los inversionistas cobraron. El proyecto quedó liquidado.",
        _ => $"Estado actual: {estado}.",
    };
}

/// <summary>RF-09: aviso a los analistas de que hay un proyecto nuevo por evaluar.</summary>
public class AvisoProyectoPorEvaluar(ICanalAviso canal, string proyecto) : Aviso(canal)
{
    protected override string Asunto => $"Proyecto por evaluar: «{proyecto}»";
    protected override string Cuerpo => $"El productor envió «{proyecto}» a evaluación técnica. Está en la lista de Evaluación.";
}
