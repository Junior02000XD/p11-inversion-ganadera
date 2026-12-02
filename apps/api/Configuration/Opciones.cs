using System.ComponentModel.DataAnnotations;

namespace P11.Api.Configuration;

// Configuración inyectada en lugar de Singleton (análisis de patrones, §8.5): cada sección de
// appsettings se valida al arrancar y llega a los servicios como dependencia explícita (IOptions<T>).
// No hay acceso global ni estado compartido mutable, y en las pruebas se reemplaza sin trucos.

/// <summary>Reglas de RF-02: bloqueo al 5.º intento fallido durante 15 minutos.</summary>
public class ReglasSeguridadOptions
{
    public const string Seccion = "ReglasSeguridad";
    [Range(1, 20)] public int MaxIntentosFallidos { get; set; } = 5;
    [Range(1, 1440)] public int MinutosBloqueo { get; set; } = 15;
    [Range(8, 128)] public int LongitudMinimaContrasena { get; set; } = 8;
}

/// <summary>Código OTP por correo (RNF-01).</summary>
public class OtpOptions
{
    public const string Seccion = "Otp";
    [Range(4, 8)] public int Digitos { get; set; } = 6;
    [Range(1, 60)] public int MinutosVigencia { get; set; } = 10;
    [Range(1, 10)] public int MaxIntentos { get; set; } = 3;
}

/// <summary>Almacenamiento cifrado de archivos (RNF-02).</summary>
public class ArchivosOptions
{
    public const string Seccion = "Archivos";
    [Required] public string Carpeta { get; set; } = "App_Data/archivos";
    /// <summary>Clave AES-256 en base64 (32 bytes). Nunca en el repositorio.</summary>
    [Required] public string ClaveBase64 { get; set; } = "";
    [Range(1, 50_000_000)] public int TamanoMaximoBytes { get; set; } = 5_000_000;
    /// <summary>Por debajo de este tamaño la imagen se considera ilegible (RF-03).</summary>
    [Range(1, 1_000_000)] public int TamanoMinimoImagenBytes { get; set; } = 1024;

    public static bool EsClaveAes256(string base64)
    {
        try { return Convert.FromBase64String(base64).Length == 32; }
        catch (FormatException) { return false; }
    }
}

public class JwtOptions
{
    public const string Seccion = "Jwt";
    [Required] public string Emisor { get; set; } = "p11-api";
    [Required] public string Audiencia { get; set; } = "p11-clientes";
    /// <summary>Clave HMAC-SHA256 en base64, de al menos 32 bytes. Nunca en el repositorio.</summary>
    [Required] public string ClaveFirma { get; set; } = "";
    [Range(5, 1440)] public int MinutosVigencia { get; set; } = 120;

    public static bool EsClaveDeFirmaValida(string base64)
    {
        try { return Convert.FromBase64String(base64).Length >= 32; }
        catch (FormatException) { return false; }
    }
}

public class CorreoOptions
{
    public const string Seccion = "Correo";
    [Required] public string Host { get; set; } = "localhost";
    [Range(1, 65535)] public int Puerto { get; set; } = 1025;
    public bool UsarSsl { get; set; }
    public string? Usuario { get; set; }
    public string? Contrasena { get; set; }
    [Required, EmailAddress] public string Remitente { get; set; } = "no-responder@p11.local";
    public string NombreRemitente { get; set; } = "Bovium";
}

/// <summary>Proveedor de verificación de identidad simulado (RF-03).</summary>
public class VerificacionOptions
{
    public const string Seccion = "Verificacion";
    /// <summary>Coincidencia rostro-documento mínima para verificar sin revisión manual.</summary>
    [Range(0.0, 1.0)] public double UmbralCoincidencia { get; set; } = 0.80;
    /// <summary>Puntaje que devuelve el simulador cuando no se fuerza la revisión.</summary>
    [Range(0.0, 1.0)] public double PuntajeSimulado { get; set; } = 0.92;
}

/// <summary>Plazos de la inversión: la reserva del cupo (RF-13) y la ronda de financiamiento (RF-10, RF-17).</summary>
public class PlazosOptions
{
    public const string Seccion = "Plazos";
    [Range(5, 1440)] public int MinutosReserva { get; set; } = 30;
    [Range(1, 180)] public int DiasRonda { get; set; } = 30;
    /// <summary>Desde que se aprueba la liquidación hasta que queda firme (RF-24).</summary>
    [Range(1, 60)] public int DiasReclamo { get; set; } = 5;
}

/// <summary>Esquema de comisión y rangos productivos (RF-19, RF-23). Son supuestos del equipo, por eso se pueden cambiar sin programar.</summary>
public class ReglasNegocioOptions
{
    public const string Seccion = "ReglasNegocio";
    /// <summary>Comisión de éxito de la plataforma: % de la utilidad, solo si hay ganancia.</summary>
    [Range(0, 30)] public decimal ComisionPct { get; set; } = 5;
    /// <summary>Engorde: kg por día que un animal puede ganar o perder sin que el dato parezca un error.</summary>
    [Range(-5, 0)] public decimal GananciaDiariaMinimaKg { get; set; } = -0.3m;
    [Range(0.1, 5)] public decimal GananciaDiariaMaximaKg { get; set; } = 1.8m;
    /// <summary>Lechería: cuánto pueden variar los litros por día entre dos registros, en %.</summary>
    [Range(1, 100)] public decimal VariacionLitrosPct { get; set; } = 30;
}

/// <summary>Bot de Telegram para el canal de avisos (todavía no hay usuarios con chat vinculado).</summary>
public class TelegramOptions
{
    public const string Seccion = "Telegram";
    [Required] public string Token { get; set; } = "";
}
