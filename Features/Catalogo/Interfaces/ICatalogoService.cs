using semillero_catalogo_api.Features.Catalogo.Dtos;

namespace semillero_catalogo_api.Features.Catalogo.Interfaces;

public interface ICatalogoService
{
    /// <summary>El árbol completo: catálogo → categorías → subcategorías → modelos → productos.</summary>
    NodoCatalogoDto ObtenerArbol();

    /// <summary>Solo la rama de una categoría.</summary>
    NodoCatalogoDto ObtenerCategoria(int categoriaId);

    /// <summary>La ficha de un producto con la descripción en el idioma pedido o en inglés.</summary>
    ProductoCatalogoResponseDto ObtenerProducto(int productoId, string idioma);

    /// <summary>Los idiomas disponibles y cuántos modelos están traducidos a cada uno.</summary>
    List<CoberturaIdiomaDto> ObtenerCoberturaIdiomas();
}
