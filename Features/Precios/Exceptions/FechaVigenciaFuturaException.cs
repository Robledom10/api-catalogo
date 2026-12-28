using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>El precio nuevo no puede empezar en el futuro. Se responde 422.</summary>
public sealed class FechaVigenciaFuturaException : ReglaCatalogoException
{
    public const string Codigo = "FECHA_VIGENCIA_FUTURA";

    public FechaVigenciaFuturaException(DateTime desde)
        : base($"El precio no puede empezar en el futuro ({desde:yyyy-MM-dd}).", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
