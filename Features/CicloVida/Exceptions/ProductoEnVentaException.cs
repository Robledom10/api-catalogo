using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.CicloVida.Exceptions;

/// <summary>Se intentó descontinuar un producto que sigue en venta. Se responde 409.</summary>
public sealed class ProductoEnVentaException : ReglaCatalogoException
{
    public const string Codigo = "PRODUCTO_EN_VENTA";

    public ProductoEnVentaException()
        : base("No se puede descontinuar un producto que sigue en venta: primero hay que retirarlo.", Codigo, StatusCodes.Status409Conflict)
    {
    }
}
