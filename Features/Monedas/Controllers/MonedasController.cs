using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Features.Monedas.Dtos;
using semillero_catalogo_api.Features.Monedas.Interfaces;

namespace semillero_catalogo_api.Features.Monedas.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/monedas")]
[Tags("Monedas")]
public class MonedasController : ControllerBase
{
    private readonly IMonedaService _monedas;
    private readonly IResponseBuilder _respuesta;

    public MonedasController(IMonedaService monedas, IResponseBuilder respuesta)
    {
        _monedas = monedas;
        _respuesta = respuesta;
    }

    [HttpGet]
    [EndpointSummary("Lista las monedas en las que se puede cotizar y su tasa más reciente.")]
    [ProducesResponseType<Response<IReadOnlyList<MonedaResponseDto>>>(StatusCodes.Status200OK)]
    public IActionResult Listar()
    {
        IReadOnlyList<MonedaResponseDto> monedas = _monedas.Listar();
        return _respuesta.Ok(monedas);
    }

    [HttpGet("{codigo:length(3)}/tasa")]
    [EndpointSummary("Da la tasa de una moneda en una fecha, o la más reciente anterior si ese día no hay.")]
    [ProducesResponseType<Response<TasaCambioResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult ObtenerTasa(
        string codigo,
        // El tipo datetime de SQL Server empieza en 1753; una fecha anterior fallaría en la base con un 500.
        [FromQuery, Range(typeof(DateTime), "1753-01-01", "9999-12-30", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "La fecha debe estar entre 1753-01-01 y 9999-12-30.")]
        DateTime? fecha)
    {
        TasaCambioResponseDto tasa = _monedas.ObtenerTasa(codigo, fecha);
        return _respuesta.Ok(tasa);
    }
}
