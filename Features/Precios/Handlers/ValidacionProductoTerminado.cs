using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>Regla 1: solo los productos terminados tienen precio (los componentes no se venden).</summary>
public sealed class ValidacionProductoTerminado : ValidacionPrecio
{
    protected override void Revisar(ContextoCambioPrecio contexto)
    {
        if (!contexto.Producto.EsTerminado)
        {
            throw new ProductoSinPrecioException(contexto.Producto.ProductoId);
        }
    }
}
