namespace semillero_catalogo_api.Features.Monedas.Dtos;

/// <summary>
/// Moneda en la que se puede cotizar el catálogo, con su tasa más reciente.
/// </summary>
public sealed class MonedaResponseDto
{
    public string Codigo { get; set; } = default!;
    public string Nombre { get; set; } = default!;
    public decimal Tasa { get; set; }
    public DateTime? FechaTasa { get; set; }
}
