namespace semillero_catalogo_api.Features.Resenas.Dtos;

/// <summary>Promedio y distribución de las reseñas de un producto.</summary>
public sealed class ResumenResenasResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public int Total { get; set; }

    /// <summary>Promedio de estrellas con 2 decimales. Es 0 si el producto no tiene reseñas.</summary>
    public decimal Promedio { get; set; }

    /// <summary>Siempre 5 elementos, de 5 estrellas a 1, aunque alguno tenga cantidad 0.</summary>
    public List<EstrellasDto> Distribucion { get; set; } = new List<EstrellasDto>();
}
