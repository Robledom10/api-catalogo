namespace semillero_catalogo_api.Features.Resenas.Dtos;

/// <summary>
/// Una reseña, como la ve el cliente.
/// No incluye el email: es un dato personal y no hace falta mostrarlo.
/// </summary>
public sealed class ResenaResponseDto
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public int Calificacion { get; set; }
    public string? Comentario { get; set; }
    public DateTime Fecha { get; set; }
}
