using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>La Idempotency-Key ya se usó con otros datos (otro producto, precio o fecha). Se responde 422.</summary>
public sealed class ClaveIdempotenciaReutilizadaException : ReglaCatalogoException
{
    public const string Codigo = "CLAVE_IDEMPOTENCIA_REUTILIZADA";

    public ClaveIdempotenciaReutilizadaException()
        : base("Esta Idempotency-Key ya se usó con otros datos. Use una clave nueva para un cambio distinto.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
