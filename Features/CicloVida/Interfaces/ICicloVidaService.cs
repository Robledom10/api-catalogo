using semillero_catalogo_api.Features.CicloVida.Dtos;

namespace semillero_catalogo_api.Features.CicloVida.Interfaces;

public interface ICicloVidaService
{
    CicloVidaResponseDto Consultar(int productoId);
    CicloVidaResponseDto Retirar(int productoId);
    CicloVidaResponseDto Reingresar(int productoId);
    CicloVidaResponseDto Descontinuar(int productoId);

    IReadOnlyList<CicloVidaResumenResponseDto> Resumir();
}
