namespace semillero_catalogo_api.Features.Monedas.Dtos;

/// <summary>Cuánto vale 1 USD en otra moneda en un día dado.</summary>
public sealed class TasaCambioResponseDto
{
    public string Moneda { get; set; } = default!;
    public decimal Tasa { get; set; }

    public DateTime FechaConsultada { get; set; }

    /// <summary>Día de la tasa que de verdad se usó. Es null para la moneda base, que no necesita tasa.</summary>
    public DateTime? FechaTasa { get; set; }

    /// <summary>True cuando ese día no había tasa y se usó la más reciente anterior.</summary>
    public bool EsTasaAnterior { get; set; }
}
