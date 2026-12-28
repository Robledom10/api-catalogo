using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>Regla 5: el precio nuevo debe ser al menos el costo vigente en esa fecha más el 15 %.</summary>
public sealed class ValidacionMargenMinimo : ValidacionPrecio
{
    protected override void Revisar(ContextoCambioPrecio contexto)
    {
        decimal precioMinimo = ReglasPrecio.CalcularPrecioMinimo(contexto.Producto.Costo, ReglasPrecio.MargenMinimoPorcentaje);

        if (contexto.PrecioNuevo < precioMinimo)
        {
            throw new PrecioBajoMargenException(contexto.PrecioNuevo, precioMinimo);
        }
    }
}
