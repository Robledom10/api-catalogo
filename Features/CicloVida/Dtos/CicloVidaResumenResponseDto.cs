namespace semillero_catalogo_api.Features.CicloVida.Dtos;

/// <summary>
/// Cuántos productos hay en un estado, separando productos terminados y componentes.
/// </summary>
public sealed class CicloVidaResumenResponseDto
{
    public string Estado { get; set; } = default!;
    public int Total { get; set; }
    public int Terminados { get; set; }
    public int Componentes { get; set; }
}
