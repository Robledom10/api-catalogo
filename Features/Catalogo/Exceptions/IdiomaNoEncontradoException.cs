using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Catalogo.Exceptions;

/// <summary>El código de idioma no existe en Production.Culture. Se responde 404.</summary>
public sealed class IdiomaNoEncontradoException : ReglaCatalogoException
{
    public const string Codigo = "IDIOMA_NO_ENCONTRADO";

    public IdiomaNoEncontradoException(string idioma)
        : base($"El idioma '{idioma}' no existe. Consulte los disponibles en /api/v1/catalogo/idiomas.", Codigo, StatusCodes.Status404NotFound)
    {
    }
}
