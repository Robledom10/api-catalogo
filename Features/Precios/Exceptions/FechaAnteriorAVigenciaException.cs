using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>El precio nuevo debe empezar después del último día que ya tiene precio, para que los periodos no se crucen. Se responde 422.</summary>
public sealed class FechaAnteriorAVigenciaException : ReglaCatalogoException
{
    public const string Codigo = "FECHA_ANTERIOR_A_VIGENCIA";

    public FechaAnteriorAVigenciaException(DateTime desde, DateTime ultimaFechaConPrecio)
        : base($"El precio no puede empezar el {desde:yyyy-MM-dd}: el historial ya tiene precio el {ultimaFechaConPrecio:yyyy-MM-dd}. Debe empezar después de ese día.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
