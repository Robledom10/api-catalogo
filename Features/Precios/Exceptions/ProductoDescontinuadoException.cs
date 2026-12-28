using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>A un producto descontinuado ya no se le cambia el precio. Se responde 422.</summary>
public sealed class ProductoDescontinuadoException : ReglaCatalogoException
{
    public const string Codigo = "PRODUCTO_DESCONTINUADO";

    public ProductoDescontinuadoException(int productoId)
        : base($"El producto {productoId} está descontinuado: su precio ya no se puede cambiar.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
