using semillero_catalogo_api.Features.Monedas.Dtos;
using semillero_catalogo_api.Features.Monedas.Interfaces;
using semillero_catalogo_api.Features.Monedas.Models;

namespace semillero_catalogo_api.Features.Monedas.Services;

/// <summary>Los precios ya están en dólares: la tasa siempre es 1 y no hace falta consultar la base.</summary>
public sealed class EstrategiaTasaBase : IEstrategiaTasa
{
    /// <summary>Solo se encarga del dólar.</summary>
    public bool Aplica(string moneda)
    {
        return moneda == CodigosMoneda.Base;
    }

    public TasaCambioResponseDto Obtener(string moneda, DateTime? fecha)
    {
        // Sin fecha se usa hoy.
        DateTime dia = (fecha ?? DateTime.Today).Date;
        dia = DateTime.SpecifyKind(dia, DateTimeKind.Unspecified);

        TasaCambioResponseDto respuesta = new TasaCambioResponseDto();
        respuesta.Moneda = moneda;
        respuesta.Tasa = 1m;
        respuesta.FechaConsultada = dia;
        // FechaTasa queda en null y EsTasaAnterior en false: el dólar no usa tasa.
        return respuesta;
    }
}
