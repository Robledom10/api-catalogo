namespace semillero_catalogo_api.Features.Precios.Models;

/// <summary>Fila que devuelven PrecioQueries.Producto y PrecioQueries.ProductosEnVenta.</summary>
public sealed class FilaProductoPrecio
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public decimal Precio { get; set; }
    public decimal Costo { get; set; }

    /// <summary>True si es un producto terminado (se vende); false si es un componente (pieza para fabricar).</summary>
    public bool EsTerminado { get; set; }
}
