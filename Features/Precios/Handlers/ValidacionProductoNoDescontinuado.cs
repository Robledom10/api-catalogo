using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>Regla 2: a un producto descontinuado ya no se le cambia el precio.</summary>
public sealed class ValidacionProductoNoDescontinuado : ValidacionPrecio
{
    protected override void Revisar(ContextoCambioPrecio contexto)
    {
        if (contexto.Producto.FechaDescontinuacion is not null)
        {
            throw new ProductoDescontinuadoException(contexto.Producto.ProductoId);
        }
    }
}
