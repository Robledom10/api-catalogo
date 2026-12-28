namespace semillero_catalogo_api.Features.Catalogo.Dtos;

/// <summary>Un nodo del árbol en la respuesta. Hijos está vacío en los productos (las hojas).</summary>
public sealed class NodoCatalogoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = default!;

    /// <summary>CATALOGO, CATEGORIA, SUBCATEGORIA, MODELO o PRODUCTO.</summary>
    public string Nivel { get; set; } = default!;

    public int ProductosEnVenta { get; set; }

    /// <summary>null cuando el nodo no tiene productos en venta.</summary>
    public decimal? PrecioMinimo { get; set; }

    /// <summary>null cuando el nodo no tiene productos en venta.</summary>
    public decimal? PrecioMaximo { get; set; }

    public List<NodoCatalogoDto> Hijos { get; set; } = new List<NodoCatalogoDto>();
}
