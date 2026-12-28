using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Features.Catalogo.Dtos;
using semillero_catalogo_api.Features.Catalogo.Interfaces;

namespace semillero_catalogo_api.Features.Catalogo.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/catalogo")]
[Tags("Catálogo")]
public class CatalogoController : ControllerBase
{
    private readonly ICatalogoService _catalogo;
    private readonly IResponseBuilder _respuesta;

    public CatalogoController(ICatalogoService catalogo, IResponseBuilder respuesta)
    {
        _catalogo = catalogo;
        _respuesta = respuesta;
    }

    [HttpGet("arbol")]
    [EndpointSummary("Árbol del catálogo (categoría → subcategoría → modelo → producto) con productos en venta y precio mínimo y máximo en cada nivel.")]
    [ProducesResponseType<Response<NodoCatalogoDto>>(StatusCodes.Status200OK)]
    public IActionResult ObtenerArbol()
    {
        NodoCatalogoDto arbol = _catalogo.ObtenerArbol();
        return _respuesta.Ok(arbol);
    }

    [HttpGet("categorias/{id:int}")]
    [EndpointSummary("La rama del árbol de una sola categoría.")]
    [ProducesResponseType<Response<NodoCatalogoDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    public IActionResult ObtenerCategoria(int id)
    {
        NodoCatalogoDto categoria = _catalogo.ObtenerCategoria(id);
        return _respuesta.Ok(categoria);
    }

    [HttpGet("productos/{id:int}")]
    [EndpointSummary("Ficha de un producto con la descripción en el idioma pedido. Si no hay traducción, la entrega en inglés y lo indica.")]
    [ProducesResponseType<Response<ProductoCatalogoResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    public IActionResult ObtenerProducto(
        int id,
        // Si la URL no trae idioma, se usa inglés.
        [FromQuery, StringLength(6, MinimumLength = 2, ErrorMessage = "idioma debe tener entre 2 y 6 caracteres, por ejemplo es o zh-cht.")] string idioma = "en")
    {
        ProductoCatalogoResponseDto ficha = _catalogo.ObtenerProducto(id, idioma);

        // El mensaje del envelope avisa cuando se usó el respaldo.
        string mensaje = "Descripción en el idioma solicitado.";
        if (ficha.UsoRespaldo)
        {
            mensaje = $"No hay descripción en '{ficha.IdiomaSolicitado}': se entrega en inglés.";
        }

        if (ficha.Descripcion is null)
        {
            mensaje = "El producto no tiene descripción en ningún idioma.";
        }

        return _respuesta.Ok(ficha, mensaje);
    }

    [HttpGet("idiomas")]
    [EndpointSummary("Idiomas disponibles y cuántos modelos tienen descripción en cada uno, comparado con inglés.")]
    [ProducesResponseType<Response<List<CoberturaIdiomaDto>>>(StatusCodes.Status200OK)]
    public IActionResult ObtenerCoberturaIdiomas()
    {
        List<CoberturaIdiomaDto> cobertura = _catalogo.ObtenerCoberturaIdiomas();
        return _respuesta.Ok(cobertura);
    }
}
