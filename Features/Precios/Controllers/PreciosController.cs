using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Features.Precios.Dtos;
using semillero_catalogo_api.Features.Precios.Interfaces;
using semillero_catalogo_api.Features.Precios.Models;

namespace semillero_catalogo_api.Features.Precios.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Tags("Precios")]
public class PreciosController : ControllerBase
{
    // Header que se agrega a la respuesta cuando se devuelve el resultado guardado de una petición repetida.
    public const string HeaderRepetida = "Idempotency-Replayed";

    private readonly IPrecioService _precios;
    private readonly ICambioPrecioService _cambios;
    private readonly IResponseBuilder _respuesta;

    // _cambios recibe el decorador CambioPrecioIdempotente (ver PreciosExtensions), pero aquí solo se ve la interfaz.
    public PreciosController(IPrecioService precios, ICambioPrecioService cambios, IResponseBuilder respuesta)
    {
        _precios = precios;
        _cambios = cambios;
        _respuesta = respuesta;
    }

    [HttpGet("productos/{id:int}/precios")]
    [EndpointSummary("Muestra el precio actual de un producto y todos sus periodos de precio.")]
    [ProducesResponseType<Response<HistorialPreciosResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    public IActionResult ObtenerHistorial(int id)
    {
        HistorialPreciosResponseDto historial = _precios.ObtenerHistorial(id);
        return _respuesta.Ok(historial);
    }

    [HttpPost("productos/{id:int}/precios")]
    [EndpointSummary("Cambia el precio: cierra el periodo vigente y abre uno nuevo. Repetir con la misma Idempotency-Key no lo cambia dos veces.")]
    [ProducesResponseType<Response<CambioPrecioResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult CambiarPrecio(
        int id,
        [FromBody] CambioPrecioRequestDto solicitud,
        [FromHeader(Name = "Idempotency-Key"), Required(ErrorMessage = "El header Idempotency-Key es obligatorio."),
            StringLength(100, ErrorMessage = "El header Idempotency-Key admite hasta 100 caracteres.")]
        string claveIdempotencia)
    {
        CambioPrecioResponseDto cambio = _cambios.CambiarPrecio(id, solicitud, claveIdempotencia);

        if (cambio.Repetida)
        {
            Response.Headers[HeaderRepetida] = "true";
        }

        return _respuesta.Ok(cambio, "Precio cambiado.");
    }

    [HttpPost("productos/{id:int}/precios/simulacion")]
    [EndpointSummary("Revisa las reglas de un cambio de precio y muestra qué pasaría, sin guardar nada.")]
    [ProducesResponseType<Response<CambioPrecioResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult SimularCambio(int id, [FromBody] CambioPrecioRequestDto solicitud)
    {
        CambioPrecioResponseDto simulacion = _cambios.SimularCambio(id, solicitud);
        return _respuesta.Ok(simulacion, "Simulación: no se guardó nada.");
    }

    [HttpGet("productos/{id:int}/precios/conversion")]
    [EndpointSummary("Convierte el precio de un producto a otra moneda, con el precio y la tasa de la fecha.")]
    [ProducesResponseType<Response<ConversionPrecioResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult ConvertirPrecio(
        int id,
        [FromQuery, Required(ErrorMessage = "La moneda es obligatoria."),
            StringLength(3, MinimumLength = 3, ErrorMessage = "La moneda debe tener 3 letras.")]
        string moneda,
        // El tipo datetime de SQL Server empieza en 1753: una fecha anterior fallaría en la base con un 500.
        [FromQuery, Range(typeof(DateTime), "1753-01-01", "9999-12-30", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La fecha debe estar entre 1753-01-01 y 9999-12-30.")]
        DateTime? fecha)
    {
        ConversionPrecioResponseDto conversion = _precios.ConvertirPrecio(id, moneda, fecha);
        return _respuesta.Ok(conversion);
    }

    [HttpGet("productos/{id:int}/precios/margen")]
    [EndpointSummary("Compara el precio actual con el costo y dice si cumple el margen mínimo del 15 %.")]
    [ProducesResponseType<Response<MargenResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult ObtenerMargen(int id)
    {
        MargenResponseDto margen = _precios.ObtenerMargen(id);
        return _respuesta.Ok(margen);
    }

    [HttpGet("precios/alertas-margen")]
    [EndpointSummary("Lista los productos en venta cuyo precio no alcanza el costo más el porcentaje (15 % si no se manda).")]
    [ProducesResponseType<Response<List<MargenResponseDto>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status400BadRequest)]
    public IActionResult ObtenerAlertasMargen(
        [FromQuery, Range(0, 1000, ErrorMessage = "El porcentaje debe estar entre 0 y 1000.")]
        decimal porcentaje = ReglasPrecio.MargenMinimoPorcentaje)
    {
        List<MargenResponseDto> alertas = _precios.ObtenerAlertasMargen(porcentaje);
        return _respuesta.Ok(alertas);
    }
}
