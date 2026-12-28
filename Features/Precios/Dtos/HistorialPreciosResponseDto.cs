namespace semillero_catalogo_api.Features.Precios.Dtos;

/// <summary>Precio actual de un producto y todos sus periodos de precio, del más nuevo al más viejo.</summary>
public sealed class HistorialPreciosResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public decimal PrecioActual { get; set; }
    public List<PeriodoPrecioDto> Periodos { get; set; } = new List<PeriodoPrecioDto>();
}
