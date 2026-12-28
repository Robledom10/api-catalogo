using semillero_catalogo_api.Features.Resenas.Dtos;

namespace semillero_catalogo_api.Features.Resenas.Interfaces;

public interface IResenaService
{
    /// <summary>Crea una reseña si el producto está en venta y ese email no lo ha reseñado.</summary>
    ResenaResponseDto Crear(int productoId, CrearResenaRequestDto solicitud);

    /// <summary>Las reseñas de un producto, de la más nueva a la más vieja.</summary>
    List<ResenaResponseDto> ListarPorProducto(int productoId);

    /// <summary>Promedio y distribución de estrellas de un producto.</summary>
    ResumenResenasResponseDto ObtenerResumen(int productoId);

    /// <summary>Los productos con mejor promedio que tienen al menos "minimo" reseñas.</summary>
    List<ProductoValoradoDto> ObtenerMejorValorados(int top, int minimo);
}
