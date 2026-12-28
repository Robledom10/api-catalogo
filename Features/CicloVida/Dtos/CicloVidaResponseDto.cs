namespace semillero_catalogo_api.Features.CicloVida.Dtos;

/// <summary>Estado actual de un producto y a qué estados puede pasar.</summary>
public sealed class CicloVidaResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public string Estado { get; set; } = default!;
    public DateTime InicioVenta { get; set; }
    public DateTime? FinVenta { get; set; }
    public DateTime? FechaDescontinuacion { get; set; }
    public IReadOnlyList<string> TransicionesPermitidas { get; set; } = new List<string>();
}
