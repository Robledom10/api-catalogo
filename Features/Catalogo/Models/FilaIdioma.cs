namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>Fila que devuelven CatalogoQueries.Idioma y CatalogoQueries.Cobertura.</summary>
public sealed class FilaIdioma
{
    public string Idioma { get; set; } = default!;
    public string Nombre { get; set; } = default!;
    public int ModelosTraducidos { get; set; }
}
