using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Features.Resenas.Dtos;
using semillero_catalogo_api.Features.Resenas.Interfaces;

namespace semillero_catalogo_api.Features.Resenas.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Tags("Reseñas")]
public class ResenasController : ControllerBase
{
    private readonly IResenaService _resenas;
    private readonly IResponseBuilder _respuesta;

    public ResenasController(IResenaService resenas, IResponseBuilder respuesta)
    {
        _resenas = resenas;
        _respuesta = respuesta;
    }

    [HttpPost("productos/{id:int}/resenas")]
    [EndpointSummary("Crea una reseña de 1 a 5 estrellas. Solo productos en venta y una por email.")]
    [ProducesResponseType<Response<ResenaResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult Crear(int id, [FromBody] CrearResenaRequestDto solicitud)
    {
        ResenaResponseDto resena = _resenas.Crear(id, solicitud);
        return _respuesta.Ok(resena, "Reseña creada.");
    }

    [HttpGet("productos/{id:int}/resenas")]
    [EndpointSummary("Lista las reseñas de un producto, de la más nueva a la más vieja.")]
    [ProducesResponseType<Response<List<ResenaResponseDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    public IActionResult ListarPorProducto(int id)
    {
        List<ResenaResponseDto> resenas = _resenas.ListarPorProducto(id);
        return _respuesta.Ok(resenas);
    }

    [HttpGet("productos/{id:int}/resenas/resumen")]
    [EndpointSummary("Da el promedio de estrellas de un producto y cuántas reseñas hay de cada calificación.")]
    [ProducesResponseType<Response<ResumenResenasResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    public IActionResult ObtenerResumen(int id)
    {
        ResumenResenasResponseDto resumen = _resenas.ObtenerResumen(id);
        return _respuesta.Ok(resumen);
    }

    [HttpGet("resenas/mejor-valorados")]
    [EndpointSummary("Lista los productos con mejor promedio de estrellas que tienen al menos un mínimo de reseñas.")]
    [ProducesResponseType<Response<List<ProductoValoradoDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    public IActionResult ObtenerMejorValorados(
        [FromQuery, Range(1, 100, ErrorMessage = "top debe estar entre 1 y 100.")] int top = 10,
        [FromQuery, Range(1, 1000, ErrorMessage = "minimo debe estar entre 1 y 1000.")] int minimo = 1)
    {
        List<ProductoValoradoDto> productos = _resenas.ObtenerMejorValorados(top, minimo);
        return _respuesta.Ok(productos);
    }
}
