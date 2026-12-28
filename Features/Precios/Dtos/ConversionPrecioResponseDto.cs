namespace semillero_catalogo_api.Features.Precios.Dtos;

/// <summary>El precio de un producto en dólares y convertido a otra moneda.</summary>
public sealed class ConversionPrecioResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;

    /// <summary>Día del precio. Es null cuando se pidió el precio actual.</summary>
    public DateTime? Fecha { get; set; }

    public decimal PrecioUsd { get; set; }
    public string Moneda { get; set; } = default!;
    public decimal Tasa { get; set; }
    public DateTime? FechaTasa { get; set; }
    public bool EsTasaAnterior { get; set; }
    public decimal PrecioConvertido { get; set; }
}
