using P11.Api.Models;

namespace P11.Api.Services.Notifications;

/// <summary>RF-17: cómo cerró la ronda, para el inversionista.</summary>
public class AvisoRonda(ICanalAviso canal, string proyecto, bool financiada, decimal montoBs, decimal participacionPct) : Aviso(canal)
{
    protected override string Asunto => financiada ? $"«{proyecto}» se financió" : $"«{proyecto}» no se financió: te devolvemos tu aporte";

    protected override string Cuerpo => financiada
        ? $"La ronda cerró con éxito. Tu participación definitiva es {FormatoBolivia.FormatearNumero(participacionPct)} %.\nAhora se compra el ganado; lo sigues en el expediente."
        : $"La ronda cerró sin llegar al financiamiento mínimo. Te devolvemos {FormatoBolivia.FormatearBolivianos(montoBs)} completos.";
}

/// <summary>RF-20: pasó algo en el proyecto y los inversionistas tienen que saberlo.</summary>
public class AvisoIncidencia(ICanalAviso canal, string proyecto, string tipo, int cabezas, string descripcion) : Aviso(canal)
{
    protected override string Asunto => $"Incidencia en «{proyecto}»: {tipo}";
    protected override bool Urgente => true;
    protected override string Cuerpo => $"Se reportó: {descripcion}\nCabezas afectadas: {cabezas}. La evidencia está en el expediente y un analista la revisa.";
}

/// <summary>Avance del proyecto para el inversionista o el productor: compra, traslado, inicio, reclamos (RF-20 a RF-22).</summary>
public class AvisoNovedad(ICanalAviso canal, string proyecto, string titulo, string detalle) : Aviso(canal)
{
    protected override string Asunto => $"«{proyecto}»: {titulo}";
    protected override string Cuerpo => $"{detalle}\nPuedes verlo en el expediente del proyecto.";
}

/// <summary>RF-24: la liquidación está aprobada y espera la conformidad del inversionista.</summary>
public class AvisoLiquidacionAprobada(ICanalAviso canal, string proyecto, decimal montoBs, string hasta) : Aviso(canal)
{
    protected override string Asunto => $"Tu liquidación de «{proyecto}» está lista";
    protected override string Cuerpo =>
        $"Te corresponden {FormatoBolivia.FormatearBolivianos(montoBs)}. Revisa el detalle y da tu conformidad para cobrar, o reclama hasta el {hasta}.";
}

/// <summary>RF-25: resultado de la transferencia.</summary>
public class AvisoPagoLiquidacion(ICanalAviso canal, string proyecto, decimal montoBs, string? constancia, string? fallo) : Aviso(canal)
{
    protected override string Asunto => fallo is null ? $"Pago enviado: constancia {constancia}" : $"No pudimos pagarte «{proyecto}»";
    protected override string Cuerpo => fallo is null
        ? $"Transferimos {FormatoBolivia.FormatearBolivianos(montoBs)} por la liquidación de «{proyecto}».\nConstancia: {constancia}."
        : $"La transferencia falló: {fallo}\nCorrige los datos de tu cuenta en «Liquidar proyecto» y vuelve a intentarlo.";
}
