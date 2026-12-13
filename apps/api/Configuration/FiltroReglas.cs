using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using P11.Api.Dtos;
using P11.Api.Models;

namespace P11.Api.Configuration;

/// <summary>Un dato que no sirve y el campo al que pertenece (la API responde 400 y la pantalla marca el campo).</summary>
public class DatoInvalidoException(string campo, string mensaje) : Exception(mensaje)
{
    public string Campo { get; } = campo;
}

/// <summary>Lo pedido no existe o quien lo pide no puede verlo (la API responde 404).</summary>
public class NoEncontradoException(string mensaje) : Exception(mensaje);

/// <summary>Convierte las excepciones del negocio en respuestas HTTP, para no repetir try/catch en cada controlador.
/// Los controladores de los Sprints 1 y 2 responden a mano con Conflict(...) o BadRequest(...): el resultado HTTP es el mismo.</summary>
public class FiltroReglas : IExceptionFilter
{
    public void OnException(ExceptionContext contexto)
    {
        contexto.Result = contexto.Exception switch
        {
            ReglaNegocioException ex => new ConflictObjectResult(new Respuesta(ex.Message)),
            NoEncontradoException ex => new NotFoundObjectResult(new Respuesta(ex.Message)),
            DatoInvalidoException ex => new BadRequestObjectResult(
                new ValidationProblemDetails(new Dictionary<string, string[]> { [ex.Campo] = [ex.Message] })),
            _ => null,
        };
        contexto.ExceptionHandled = contexto.Result is not null;
    }
}
