using System.Globalization;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>El precio nuevo es igual al actual: no hay nada que cambiar. Se responde 422.</summary>
public sealed class PrecioSinCambioException : ReglaCatalogoException
{
    public const string Codigo = "PRECIO_SIN_CAMBIO";

    public PrecioSinCambioException(decimal precio)
        : base("El producto ya tiene el precio " + precio.ToString(CultureInfo.InvariantCulture) + ".", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
