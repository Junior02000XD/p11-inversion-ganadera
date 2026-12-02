using Microsoft.Extensions.Options;
using P11.Api.Configuration;
using P11.Api.Data;
using P11.Api.Models;

namespace P11.Api.Services.Files;

/// <summary>
/// Guarda cifrado un archivo de evidencia y lo agrega al proyecto. No confirma en la base: lo hace quien llama,
/// junto con el registro que la usa, para que no queden evidencias sueltas.
/// </summary>
public class RegistroEvidencias(AppDbContext db, IAlmacenArchivos almacen, IOptions<ArchivosOptions> opciones, TimeProvider reloj)
{
    public async Task<DocumentoArchivo> GuardarAsync(IFormFile? archivo, string campo, TipoDocumento tipo, Guid proyectoId, Guid usuarioId, CancellationToken ct)
    {
        var soloFoto = tipo is TipoDocumento.FotoAvance or TipoDocumento.EvidenciaIncidencia;
        var formatos = soloFoto ? "JPG o PNG" : "PDF, JPG o PNG";
        var maximo = opciones.Value.TamanoMaximoBytes;
        if (archivo is null || archivo.Length == 0) throw new DatoInvalidoException(campo, $"Adjunta el archivo ({formatos}).");
        if (archivo.Length > maximo) throw new DatoInvalidoException(campo, $"El archivo supera los {maximo / 1_000_000} MB.");

        using var ms = new MemoryStream();
        await archivo.CopyToAsync(ms, ct);
        var datos = ms.ToArray();
        var valido = soloFoto ? ValidadorArchivos.EsImagenLegible(datos, opciones.Value.TamanoMinimoImagenBytes) : ValidadorArchivos.EsPdfOImagen(datos);
        if (!valido) throw new DatoInvalidoException(campo, $"Formato no admitido o archivo ilegible. Usa {formatos}.");

        var documento = new DocumentoArchivo
        {
            UsuarioId = usuarioId,
            ProyectoId = proyectoId,
            Tipo = tipo,
            NombreOriginal = Path.GetFileName(archivo.FileName),
            ContentType = archivo.ContentType,
            ArchivoCifrado = await almacen.GuardarAsync(datos, ct),
            FechaCarga = reloj.GetUtcNow(),
            Estado = EstadoDocumento.Aprobado, // la evidencia la revisa el analista junto con su registro
        };
        db.Documentos.Add(documento);
        return documento;
    }
}
