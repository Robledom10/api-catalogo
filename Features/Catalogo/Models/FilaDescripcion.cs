namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>Fila que devuelve CatalogoQueries.Descripciones: la descripción de un modelo en un idioma.</summary>
public sealed class FilaDescripcion
{
    public string Idioma { get; set; } = default!;
    public string Descripcion { get; set; } = default!;
}
