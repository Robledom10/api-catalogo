namespace semillero_catalogo_api.Features.CicloVida.Models;

/// <summary>Fila que devuelven las consultas de <c>CicloVidaQueries</c>.</summary>
public sealed class FilaCicloVida
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public DateTime InicioVenta { get; set; }
    public DateTime? FinVenta { get; set; }
    public DateTime? FechaDescontinuacion { get; set; }
}
