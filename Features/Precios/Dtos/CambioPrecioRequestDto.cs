using System.ComponentModel.DataAnnotations;

namespace semillero_catalogo_api.Features.Precios.Dtos;

/// <summary>Cuerpo (JSON) de la petición para cambiar o simular un precio.</summary>
public sealed class CambioPrecioRequestDto
{
    /// <summary>Precio nuevo en dólares.</summary>
    [Range(typeof(decimal), "0.01", "100000000", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El precio debe estar entre 0.01 y 100000000.")]
    public decimal Precio { get; set; }

    /// <summary>Día en que empieza el precio nuevo. Si no lo mandan, empieza hoy.</summary>
    [Range(typeof(DateTime), "1753-01-01", "9999-12-30", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "La fecha debe estar entre 1753-01-01 y 9999-12-30.")]
    public DateTime? Desde { get; set; }
}
