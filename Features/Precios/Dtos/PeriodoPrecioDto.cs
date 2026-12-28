namespace semillero_catalogo_api.Features.Precios.Dtos;

/// <summary>Un periodo de precio: desde qué día y hasta qué día valió ese precio.</summary>
public sealed class PeriodoPrecioDto
{
    public DateTime Desde { get; set; }

    /// <summary>Último día en que valió el precio. Es null en el periodo que sigue vigente.</summary>
    public DateTime? Hasta { get; set; }

    public decimal Precio { get; set; }
}
