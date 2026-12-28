namespace semillero_catalogo_api.Features.Catalogo.Dtos;

/// <summary>La ficha de un producto, con la descripción en el idioma pedido o, si no existe, en inglés.</summary>
public sealed class ProductoCatalogoResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public string Numero { get; set; } = default!;
    public string? Color { get; set; }

    /// <summary>EN_VENTA, FUERA_DE_VENTA o DESCONTINUADO.</summary>
    public string Estado { get; set; } = default!;

    /// <summary>null en los componentes: solo los productos terminados tienen precio.</summary>
    public decimal? Precio { get; set; }

    public string? Categoria { get; set; }
    public string? Subcategoria { get; set; }
    public string? Modelo { get; set; }

    /// <summary>null si el producto no tiene descripción en ningún idioma (por ejemplo, los componentes).</summary>
    public string? Descripcion { get; set; }

    public string IdiomaSolicitado { get; set; } = default!;

    /// <summary>El idioma en que viene la descripción. null si no hay descripción.</summary>
    public string? IdiomaEntregado { get; set; }

    /// <summary>true cuando no había texto en el idioma pedido y se entregó en inglés.</summary>
    public bool UsoRespaldo { get; set; }
}
