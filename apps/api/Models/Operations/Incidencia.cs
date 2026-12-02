namespace P11.Api.Models.Operations;

public enum TipoIncidencia { Mortalidad, Enfermedad, Robo, Clima }

/// <summary>Reportada → (InformeSolicitado → Reportada) → Validada o Descartada.</summary>
public enum EstadoIncidencia { Reportada, InformeSolicitado, Validada, Descartada }

/// <summary>
/// Algo malo que pasó en el proyecto (RF-20). Una muerte o un robo bajan las cabezas vivas; el animal perdido no se
/// resta de nuevo en la liquidación, porque ya no está en la venta. Lo que sí resta es el gasto extraordinario.
/// </summary>
public class Incidencia
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProyectoId { get; init; }
    public TipoIncidencia Tipo { get; init; }
    /// <summary>Cuándo pasó en el campo.</summary>
    public DateOnly FechaOcurrencia { get; init; }
    /// <summary>Cuándo se avisó por la plataforma.</summary>
    public DateTimeOffset FechaReporte { get; init; }
    public int CabezasAfectadas { get; init; }
    public string Descripcion { get; init; } = "";
    /// <summary>Lo que costó atenderla: veterinario, medicinas, retiro del animal.</summary>
    public decimal GastoExtraordinarioBs { get; init; }
    public Guid EvidenciaId { get; init; }
    public string CorreoRegistrador { get; init; } = "";

    public EstadoIncidencia Estado { get; private set; } = EstadoIncidencia.Reportada;
    public string? PedidoAnalista { get; private set; }
    public Guid? CertificadoId { get; private set; }
    public string? Resolucion { get; private set; }
    public string? CorreoAnalista { get; private set; }
    public DateTimeOffset? FechaCierre { get; private set; }
    public ReclamoSeguro? Reclamo { get; private set; }

    public bool EstaAbierta => Estado is EstadoIncidencia.Reportada or EstadoIncidencia.InformeSolicitado;

    /// <summary>Animales que ya no están en el predio por esta incidencia.</summary>
    public int CabezasPerdidas =>
        Estado != EstadoIncidencia.Descartada && (Tipo is TipoIncidencia.Mortalidad or TipoIncidencia.Robo)
            ? CabezasAfectadas : 0;

    public void SolicitarInforme(string pedido, string correo)
    {
        ValidarAbierta();
        Estado = EstadoIncidencia.InformeSolicitado;
        PedidoAnalista = pedido;
        CorreoAnalista = correo;
    }

    public void AdjuntarCertificado(Guid documentoId)
    {
        ValidarAbierta();
        CertificadoId = documentoId;
        Estado = EstadoIncidencia.Reportada;
    }

    public void Resolver(bool validar, string resolucion, string correo, DateTimeOffset ahora)
    {
        ValidarAbierta();
        if (validar && CertificadoId is null && (Tipo is TipoIncidencia.Mortalidad or TipoIncidencia.Enfermedad))
            throw new ReglaNegocioException("Una muerte o enfermedad se valida con el certificado veterinario: pídeselo al productor.");
        Estado = validar ? EstadoIncidencia.Validada : EstadoIncidencia.Descartada;
        Resolucion = resolucion;
        CorreoAnalista = correo;
        FechaCierre = ahora;
    }

    /// <summary>RF-21: solo una incidencia validada se reclama al seguro, y una sola vez.</summary>
    public ReclamoSeguro PresentarReclamo(string aseguradora, string poliza, decimal montoBs, string correo, DateTimeOffset ahora)
    {
        if (Estado != EstadoIncidencia.Validada) throw new ReglaNegocioException("Primero valida la incidencia; después se reclama al seguro.");
        if (Reclamo is not null) throw new ReglaNegocioException("Esta incidencia ya tiene su reclamo al seguro.");
        return Reclamo = new ReclamoSeguro
        {
            IncidenciaId = Id, Aseguradora = aseguradora, NumeroPoliza = poliza, MontoReclamadoBs = montoBs,
            CorreoAnalista = correo, FechaPresentacion = ahora,
        };
    }

    private void ValidarAbierta()
    {
        if (!EstaAbierta) throw new ReglaNegocioException("Esta incidencia ya está cerrada.");
    }
}

public enum EstadoReclamoSeguro { Presentado, Pagado, Rechazado }

/// <summary>Reclamo a la aseguradora por una incidencia (RF-21). Si paga, la indemnización es un ingreso del proyecto.</summary>
public class ReclamoSeguro
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid IncidenciaId { get; init; }
    public string Aseguradora { get; init; } = "";
    public string NumeroPoliza { get; init; } = "";
    public decimal MontoReclamadoBs { get; init; }
    public DateTimeOffset FechaPresentacion { get; init; }
    public string CorreoAnalista { get; init; } = "";

    public EstadoReclamoSeguro Estado { get; private set; } = EstadoReclamoSeguro.Presentado;
    public decimal? MontoIndemnizadoBs { get; private set; }
    public string? Respuesta { get; private set; }
    public DateTimeOffset? FechaResolucion { get; private set; }

    public void RegistrarRespuesta(bool pagado, decimal? montoBs, string respuesta, DateTimeOffset ahora)
    {
        if (Estado != EstadoReclamoSeguro.Presentado) throw new ReglaNegocioException("La aseguradora ya respondió este reclamo.");
        if (pagado && (montoBs is null or <= 0)) throw new ReglaNegocioException("Indica cuánto pagó la aseguradora.");
        Estado = pagado ? EstadoReclamoSeguro.Pagado : EstadoReclamoSeguro.Rechazado;
        MontoIndemnizadoBs = pagado ? montoBs : null;
        Respuesta = respuesta;
        FechaResolucion = ahora;
    }
}
