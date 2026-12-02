using P11.Api.Services.Projects;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using P11.Api.Data;
using P11.Api.Models;
using P11.Api.Services.Auth;

namespace P11.Api.Services.Documents;

/// <summary>
/// Proxy de protección (RNF-02): tiene la misma interfaz que el visor real y se pone delante de él.
/// Solo deja abrir un documento a su dueño, al equipo interno o, si es evidencia de un proyecto, a quien puede ver el proyecto.
/// Registra cada acceso.
/// La regla depende del documento, no solo del rol, por eso no alcanza con [Authorize(Roles = ...)].
/// </summary>
public class VisorDocumentosProxy(VisorDocumentos real, AppDbContext db, AccesoProyectos acceso, ILogger<VisorDocumentosProxy> log) : IVisorDocumentos
{
    public async Task<ArchivoAbierto?> AbrirAsync(Guid documentoId, ClaimsPrincipal solicitante, CancellationToken ct = default)
    {
        var documento = await db.Documentos
            .Where(d => d.Id == documentoId)
            .Select(d => new { d.UsuarioId, d.ProyectoId })
            .FirstOrDefaultAsync(ct);
        if (documento is null) return null;

        // La evidencia de un proyecto la ven también su productor y quienes invirtieron en él (RF-22).
        var permitido = AccesoProyectos.EsInterno(solicitante)
            || solicitante.ObtenerIdUsuario() == documento.UsuarioId
            || documento.ProyectoId is { } proyectoId && await acceso.ConsultarVisibles(solicitante).AnyAsync(p => p.Id == proyectoId, ct);
        if (!permitido)
        {
            // Se responde igual que si no existiera, para no confirmar que el documento está ahí.
            log.LogWarning("{Correo} intentó abrir el documento {Documento}, que no puede ver", solicitante.ObtenerCorreo(), documentoId);
            return null;
        }

        log.LogInformation("{Correo} abrió el documento {Documento}", solicitante.ObtenerCorreo(), documentoId);
        return await real.AbrirAsync(documentoId, solicitante, ct);
    }
}
