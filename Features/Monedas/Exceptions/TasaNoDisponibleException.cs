using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Monedas.Exceptions;

/// <summary>La moneda existe pero no tiene tasa en el día pedido ni antes. Se responde 422.</summary>
public sealed class TasaNoDisponibleException : ReglaCatalogoException
{
    public const string Codigo = "TASA_NO_DISPONIBLE";

    public TasaNoDisponibleException(string moneda)
        : base($"No hay tasa de cambio a '{moneda}' en la fecha consultada ni antes.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
