using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>El producto es un componente: solo los productos terminados tienen precio. Se responde 422.</summary>
public sealed class ProductoSinPrecioException : ReglaCatalogoException
{
    public const string Codigo = "PRODUCTO_SIN_PRECIO";

    public ProductoSinPrecioException(int productoId)
        : base($"El producto {productoId} es un componente y no tiene precio de venta.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
