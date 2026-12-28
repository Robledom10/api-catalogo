using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>Regla 4: el precio nuevo debe empezar después del último día que ya tiene precio. Así los periodos nunca se cruzan ni quedan antes del último.</summary>
public sealed class ValidacionFechaPosterior : ValidacionPrecio
{
    protected override void Revisar(ContextoCambioPrecio contexto)
    {
        // Si el producto no tiene historial, cualquier fecha sirve.
        if (contexto.Producto.UltimaFechaConPrecio is null)
        {
            return;
        }

        DateTime ultimaFecha = contexto.Producto.UltimaFechaConPrecio.Value.Date;
        if (contexto.Desde <= ultimaFecha)
        {
            throw new FechaAnteriorAVigenciaException(contexto.Desde, ultimaFecha);
        }
    }
}
