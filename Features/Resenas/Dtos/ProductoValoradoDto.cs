namespace semillero_catalogo_api.Features.Resenas.Dtos;

/// <summary>Un producto del ranking de mejor valorados.</summary>
public sealed class ProductoValoradoDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public decimal Promedio { get; set; }
    public int Total { get; set; }
}
