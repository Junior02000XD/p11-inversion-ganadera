using P11.Api.Models.Settlements;

namespace P11.Api.Models;

/// <summary>Nombres con tildes y espacios de los valores que el usuario lee en mensajes y en el expediente.</summary>
public static class TextosNegocio
{
    public static string ObtenerCategoria(CategoriaGasto categoria) => categoria switch
    {
        CategoriaGasto.Alimentacion => "Alimentación",
        CategoriaGasto.ManoDeObra => "Mano de obra",
        _ => categoria.ToString(),
    };
}
