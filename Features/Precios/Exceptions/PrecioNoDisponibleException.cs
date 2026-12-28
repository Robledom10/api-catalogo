using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>El producto no tenía ningún precio vigente en la fecha pedida. Se responde 422.</summary>
public sealed class PrecioNoDisponibleException : ReglaCatalogoException
{
    public const string Codigo = "PRECIO_NO_DISPONIBLE";

    public PrecioNoDisponibleException(int productoId, DateTime fecha)
        : base($"El producto {productoId} no tenía precio el {fecha:yyyy-MM-dd}.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
