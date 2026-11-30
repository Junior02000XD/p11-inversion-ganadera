namespace P11.Api.Models.Operations;

/// <summary>Compra de animales con el dinero de la ronda (CU «Registrar compra del ganado»).</summary>
public class LoteGanado
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; init; }
    public DateOnly FechaCompra { get; init; }
    public string Proveedor { get; init; } = "";
    public int CantidadCabezas { get; init; }
    public decimal PesoPromedioKg { get; init; }
    public decimal CostoTotalBs { get; init; }
    /// <summary>Rango o lista de caravanas (aretes) que identifican a los animales.</summary>
    public string Caravanas { get; init; } = "";
    public Guid FacturaId { get; init; }
    public string CorreoRegistrador { get; init; } = "";
    public DateTimeOffset FechaRegistro { get; init; }
    public List<TrasladoGanado> Traslados { get; } = [];

    public int CabezasDespachadas => Traslados.Sum(t => t.CabezasEnviadas);
    public int CabezasRecibidas => Traslados.Sum(t => t.CabezasRecibidas);
    public bool TrasladoCompleto => CabezasDespachadas == CantidadCabezas;

    /// <summary>RNF-11: todo traslado lleva su guía GMA vigente el día de la salida.</summary>
    public void AgregarTraslado(TrasladoGanado traslado)
    {
        if (traslado.ObtenerErrorGuia() is { } error) throw new ReglaNegocioException(error);
        var pendientes = CantidadCabezas - CabezasDespachadas;
        if (traslado.CabezasEnviadas > pendientes)
            throw new ReglaNegocioException($"De este lote quedan {pendientes} cabezas por trasladar.");
        Traslados.Add(traslado);
    }
}

/// <summary>Viaje de un lote hasta el predio, con su Guía de Movimiento Animal (CU «Registrar traslado del ganado», RNF-11).</summary>
public class TrasladoGanado
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LoteId { get; init; }
    public string NumeroGuia { get; init; } = "";
    public DateOnly FechaEmisionGuia { get; init; }
    public DateOnly FechaVencimientoGuia { get; init; }
    public string Origen { get; init; } = "";
    public string Destino { get; init; } = "";
    public DateOnly FechaSalida { get; init; }
    public DateOnly FechaLlegada { get; init; }
    public int CabezasEnviadas { get; init; }
    /// <summary>Puede ser menor a las enviadas si hubo pérdidas en el camino.</summary>
    public int CabezasRecibidas { get; init; }
    public Guid GuiaDocumentoId { get; init; }
    public string CorreoRegistrador { get; init; } = "";
    public DateTimeOffset FechaRegistro { get; init; }

    public string? ObtenerErrorGuia()
    {
        if (FechaVencimientoGuia < FechaEmisionGuia) return "La guía vence antes de emitirse: revisa las fechas.";
        if (FechaSalida < FechaEmisionGuia || FechaSalida > FechaVencimientoGuia)
            return "La guía GMA no estaba vigente el día de la salida: el traslado no se registra.";
        if (FechaLlegada < FechaSalida) return "La llegada no puede ser antes que la salida.";
        if (CabezasEnviadas <= 0 || CabezasRecibidas < 0 || CabezasRecibidas > CabezasEnviadas)
            return "Las cabezas recibidas no pueden superar a las enviadas.";
        return null;
    }
}
