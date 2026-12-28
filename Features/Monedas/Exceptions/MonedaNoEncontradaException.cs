using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Monedas.Exceptions;

/// <summary>El código de moneda no existe en Sales.Currency. Se responde 404.</summary>
public sealed class MonedaNoEncontradaException : ReglaCatalogoException
{
    public const string Codigo = "MONEDA_NO_ENCONTRADA";

    public MonedaNoEncontradaException(string moneda)
        : base($"La moneda '{moneda}' no existe.", Codigo, StatusCodes.Status404NotFound)
    {
    }
}
