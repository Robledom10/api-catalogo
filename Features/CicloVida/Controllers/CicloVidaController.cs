using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optiplant.Core.Services.Response;
using semillero_catalogo_api.Features.CicloVida.Dtos;
using semillero_catalogo_api.Features.CicloVida.Interfaces;

namespace semillero_catalogo_api.Features.CicloVida.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Tags("Ciclo de vida")]
public class CicloVidaController : ControllerBase
{
    private readonly ICicloVidaService _cicloVida;
    private readonly IResponseBuilder _respuesta;

    public CicloVidaController(ICicloVidaService cicloVida, IResponseBuilder respuesta)
    {
        _cicloVida = cicloVida;
        _respuesta = respuesta;
    }

    [HttpGet("productos/{id:int}/ciclo-vida")]
    [EndpointSummary("Muestra el estado de un producto y las transiciones que permite.")]
    [ProducesResponseType<Response<CicloVidaResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    public IActionResult Consultar(int id)
    {
        CicloVidaResponseDto producto = _cicloVida.Consultar(id);
        return _respuesta.Ok(producto);
    }

    [HttpPost("productos/{id:int}/retiro")]
    [EndpointSummary("Saca un producto de venta.")]
    [ProducesResponseType<Response<CicloVidaResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status409Conflict)]
    public IActionResult Retirar(int id)
    {
        CicloVidaResponseDto producto = _cicloVida.Retirar(id);
        return _respuesta.Ok(producto, "Producto fuera de venta.");
    }

    [HttpPost("productos/{id:int}/reingreso")]
    [EndpointSummary("Vuelve a poner en venta un producto retirado.")]
    [ProducesResponseType<Response<CicloVidaResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status409Conflict)]
    public IActionResult Reingresar(int id)
    {
        CicloVidaResponseDto producto = _cicloVida.Reingresar(id);
        return _respuesta.Ok(producto, "Producto de nuevo en venta.");
    }

    [HttpPost("productos/{id:int}/descontinuacion")]
    [EndpointSummary("Descontinúa definitivamente un producto que ya está fuera de venta.")]
    [ProducesResponseType<Response<CicloVidaResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<Response<object>>(StatusCodes.Status409Conflict)]
    public IActionResult Descontinuar(int id)
    {
        CicloVidaResponseDto producto = _cicloVida.Descontinuar(id);
        return _respuesta.Ok(producto, "Producto descontinuado.");
    }

    [HttpGet("catalogo/ciclo-vida")]
    [EndpointSummary("Cuenta los productos que hay en cada estado.")]
    [ProducesResponseType<Response<IReadOnlyList<CicloVidaResumenResponseDto>>>(StatusCodes.Status200OK)]
    public IActionResult Resumir()
    {
        IReadOnlyList<CicloVidaResumenResponseDto> resumen = _cicloVida.Resumir();
        return _respuesta.Ok(resumen);
    }
}
