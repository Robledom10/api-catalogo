using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>Regla 6: el precio nuevo debe ser distinto del actual; si es igual no hay nada que cambiar.</summary>
public sealed class ValidacionPrecioDistinto : ValidacionPrecio
{
    protected override void Revisar(ContextoCambioPrecio contexto)
    {
        if (contexto.PrecioNuevo == contexto.Producto.PrecioActual)
        {
            throw new PrecioSinCambioException(contexto.PrecioNuevo);
        }
    }
}
