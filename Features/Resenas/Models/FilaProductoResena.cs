namespace semillero_catalogo_api.Features.Resenas.Models;

/// <summary>Fila que devuelven ResenaQueries.Producto y ResenaQueries.ProductoParaResena.</summary>
public sealed class FilaProductoResena
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public DateTime? FinVenta { get; set; }
    public DateTime? FechaDescontinuacion { get; set; }
}
