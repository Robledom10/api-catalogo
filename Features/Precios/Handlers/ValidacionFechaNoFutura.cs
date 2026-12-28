using semillero_catalogo_api.Features.Precios.Exceptions;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Handlers;

/// <summary>Regla 3: el precio nuevo no puede empezar en el futuro.</summary>
public sealed class ValidacionFechaNoFutura : ValidacionPrecio
{
    protected override void Revisar(ContextoCambioPrecio contexto)
    {
        if (contexto.Desde > contexto.Hoy)
        {
            throw new FechaVigenciaFuturaException(contexto.Desde);
        }
    }
}
