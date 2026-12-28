using System.Globalization;
using semillero_catalogo_api.Shared.Exceptions;

namespace semillero_catalogo_api.Features.Precios.Exceptions;

/// <summary>El precio no alcanza el costo más el 15 %. Se responde 422.</summary>
public sealed class PrecioBajoMargenException : ReglaCatalogoException
{
    public const string Codigo = "PRECIO_BAJO_MARGEN";

    public PrecioBajoMargenException(decimal precio, decimal precioMinimo)
        : base("El precio " + precio.ToString(CultureInfo.InvariantCulture) + " está por debajo del mínimo permitido (" + precioMinimo.ToString(CultureInfo.InvariantCulture) + "): costo más 15 %.", Codigo, StatusCodes.Status422UnprocessableEntity)
    {
    }
}
