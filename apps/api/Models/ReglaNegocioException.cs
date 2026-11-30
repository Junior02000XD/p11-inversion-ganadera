namespace P11.Api.Models;

/// <summary>Se pidió algo que las reglas del negocio no permiten ahora (la API responde 409 con este mensaje).</summary>
public class ReglaNegocioException(string mensaje) : InvalidOperationException(mensaje);
