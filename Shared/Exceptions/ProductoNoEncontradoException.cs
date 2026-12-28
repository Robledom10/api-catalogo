namespace semillero_catalogo_api.Shared.Exceptions;

/// <summary>El producto no existe en Production.Product. Se responde 404.</summary>
public sealed class ProductoNoEncontradoException : ReglaCatalogoException
{
    public const string Codigo = "PRODUCTO_NO_ENCONTRADO";

    public ProductoNoEncontradoException(int id)
        : base($"El producto {id} no existe.", Codigo, StatusCodes.Status404NotFound)
    {
    }
}
