using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Resenas.Exceptions;

/// <summary>Solo se pueden reseñar productos que están en venta. Se responde 422.</summary>
public sealed class ProductoNoEnVentaException : ReglaCatalogoException
{
    public const string Codigo = "PRODUCTO_NO_EN_VENTA";

    public ProductoNoEnVentaException(int productoId, string estado)
        : base($"El producto {productoId} no se puede reseñar porque está en estado {estado}.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
