namespace P11.Api.Models;

/// <summary>Estados de verificación de identidad (RF-04).</summary>
public enum EstadoVerificacion { Pendiente, EnRevision, Verificado, Rechazado }

/// <summary>Para qué sirve el código OTP (RNF-01): registrarse, invertir, aprobar una liquidación o cobrarla.</summary>
public enum PropositoOtp { ConfirmarRegistro, FirmarContrato, AprobarLiquidacion, CobrarLiquidacion }

public enum TipoDocumento
{
    // Identidad (RF-03)
    CiFrente, CiDorso, Selfie,
    // Productor y predio (RF-05)
    Runsa, TituloPropiedad, ContratoAlquiler,
    // Evidencias de un proyecto (RF-18, RF-20, RF-23, RNF-11)
    FacturaCompra, GuiaMovimiento, FotoAvance, EvidenciaIncidencia, CertificadoVeterinario, ComprobanteGasto, FacturaVenta
}

public enum EstadoDocumento { Pendiente, Aprobado, Rechazado }

public enum LineaProductiva { Engorde, Lecheria }

/// <summary>Estados del proyecto (EST-3). El comportamiento de cada uno está en Models/Projects/States.</summary>
public enum EstadoProyecto
{
    Borrador, EnRevision, Rechazado, EnFinanciamiento,
    CerradoSinFondos, EnCompraYTraslado, EnEjecucion, Vendido, EnLiquidacion, Liquidado
}

/// <summary>Nivel de riesgo que asigna el analista al publicar (RF-10); el catálogo filtra por él (RF-11).</summary>
public enum NivelRiesgo { Bajo, Medio, Alto }
