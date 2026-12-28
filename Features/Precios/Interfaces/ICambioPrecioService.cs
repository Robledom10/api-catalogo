using semillero_catalogo_api.Features.Precios.Dtos;

namespace semillero_catalogo_api.Features.Precios.Interfaces;

/// <summary>Cambios de precio. La implementan CambioPrecioService (el cambio real) y CambioPrecioIdempotente (el decorador).</summary>
public interface ICambioPrecioService
{
    /// <summary>Revisa las reglas, cierra el periodo vigente, abre el nuevo y actualiza el precio del producto.</summary>
    /// <param name="claveIdempotencia">Valor del header Idempotency-Key. Lo usa el decorador para no repetir el cambio.</param>
    CambioPrecioResponseDto CambiarPrecio(int productoId, CambioPrecioRequestDto solicitud, string claveIdempotencia);

    /// <summary>Revisa las mismas reglas y dice qué pasaría, sin guardar nada.</summary>
    CambioPrecioResponseDto SimularCambio(int productoId, CambioPrecioRequestDto solicitud);
}
