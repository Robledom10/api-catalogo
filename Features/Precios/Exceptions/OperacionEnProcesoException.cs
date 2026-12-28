using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>Otra petición con la misma Idempotency-Key se está procesando en este momento. Se responde 409.</summary>
public sealed class OperacionEnProcesoException : ReglaCatalogoException
{
    public const string Codigo = "OPERACION_EN_PROCESO";

    public OperacionEnProcesoException()
        : base("Ya hay una petición con esta Idempotency-Key en proceso. Intente de nuevo en unos segundos.", Codigo, StatusCodes.Status409Conflict)
    {
    }
}
