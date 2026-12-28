using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Catalogo.Exceptions;

/// <summary>La categoría no existe o no tiene modelos. Se responde 404.</summary>
public sealed class CategoriaNoEncontradaException : ReglaCatalogoException
{
    public const string Codigo = "CATEGORIA_NO_ENCONTRADA";

    public CategoriaNoEncontradaException(int categoriaId)
        : base($"La categoría {categoriaId} no existe.", Codigo, StatusCodes.Status404NotFound)
    {
    }
}
