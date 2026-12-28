using System.ComponentModel.DataAnnotations;

namespace semillero_catalogo_api.Features.Resenas.Dtos;

/// <summary>Cuerpo (JSON) para crear una reseña. Los tamaños máximos son los de las columnas de Production.ProductReview.</summary>
public sealed class CrearResenaRequestDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(50, ErrorMessage = "El nombre admite hasta 50 caracteres.")]
    public string Nombre { get; set; } = default!;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no es válido.")]
    [StringLength(50, ErrorMessage = "El email admite hasta 50 caracteres.")]
    public string Email { get; set; } = default!;

    [Range(1, 5, ErrorMessage = "La calificación debe ser de 1 a 5.")]
    public int Calificacion { get; set; }

    [StringLength(3850, ErrorMessage = "El comentario admite hasta 3850 caracteres.")]
    public string? Comentario { get; set; }
}
