namespace semillero_catalogo_api.Features.Precios.Dtos;

/// <summary>Compara el precio de un producto con su costo y dice si cumple el margen mínimo.</summary>
public sealed class MargenResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public decimal Precio { get; set; }
    public decimal Costo { get; set; }

    /// <summary>Precio más bajo permitido: costo + margen mínimo, redondeado hacia arriba al centavo.</summary>
    public decimal PrecioMinimo { get; set; }

    /// <summary>Cuánto gana sobre el costo, en porcentaje. Ejemplo: costo 100 y precio 130 → 30.</summary>
    public decimal MargenPorcentaje { get; set; }

    public bool CumpleMargen { get; set; }
}
