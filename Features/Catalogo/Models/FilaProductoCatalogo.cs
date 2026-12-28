namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>Fila que devuelve CatalogoQueries.Producto. Categoría, subcategoría y modelo son null en los componentes.</summary>
public sealed class FilaProductoCatalogo
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public string Numero { get; set; } = default!;
    public string? Color { get; set; }
    public bool Terminado { get; set; }
    public decimal Precio { get; set; }
    public DateTime? FinVenta { get; set; }
    public DateTime? FechaDescontinuacion { get; set; }
    public string? Categoria { get; set; }
    public string? Subcategoria { get; set; }
    public int? ModeloId { get; set; }
    public string? Modelo { get; set; }
}
