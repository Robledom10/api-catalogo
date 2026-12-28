namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>Fila que devuelve CatalogoQueries.ProductosDelArbol: un producto con su categoría, su subcategoría y su modelo.</summary>
public sealed class FilaProductoArbol
{
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = default!;
    public int SubcategoriaId { get; set; }
    public string Subcategoria { get; set; } = default!;
    public int ModeloId { get; set; }
    public string Modelo { get; set; } = default!;
    public int ProductoId { get; set; }
    public string Producto { get; set; } = default!;
    public decimal Precio { get; set; }
    public DateTime? FinVenta { get; set; }
    public DateTime? FechaDescontinuacion { get; set; }
}
