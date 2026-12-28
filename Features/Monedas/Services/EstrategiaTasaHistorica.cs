using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.Monedas.Dtos;
using semillero_catalogo_api.Features.Monedas.Exceptions;
using semillero_catalogo_api.Features.Monedas.Interfaces;
using semillero_catalogo_api.Features.Monedas.Models;
using semillero_catalogo_api.Features.Monedas.Queries;

namespace semillero_catalogo_api.Features.Monedas.Services;

/// <summary>Lee de Sales.CurrencyRate la tasa del día pedido, o la más reciente anterior.</summary>
public sealed class EstrategiaTasaHistorica : IEstrategiaTasa
{
    private readonly IDatabaseContext _contexto;

    public EstrategiaTasaHistorica(IDatabaseContextFactory fabricaContexto)
    {
        _contexto = fabricaContexto.Create();
    }

    /// <summary>Se encarga de todas las monedas menos el dólar.</summary>
    public bool Aplica(string moneda)
    {
        return moneda != CodigosMoneda.Base;
    }

    public TasaCambioResponseDto Obtener(string moneda, DateTime? fecha)
    {
        // Sin fecha se usa hoy.
        DateTime dia = (fecha ?? DateTime.Today).Date;
        // DateTime.Today trae la zona horaria del servidor (sale como "-05:00" en el JSON).
        // Se le quita para que se vea igual que las fechas que vienen de la base.
        dia = DateTime.SpecifyKind(dia, DateTimeKind.Unspecified);

        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@moneda"] = moneda;
        parametros["@base"] = CodigosMoneda.Base;
        parametros["@fecha"] = dia;

        return _contexto.Execute(conexion =>
        {
            FilaTasa? fila = DbExecutor.Execute(conexion, MonedaQueries.TasaDelDiaOAnterior, parametros)
                .Reader()
                .ToDto<FilaTasa>();

            if (fila is not null)
            {
                TasaCambioResponseDto respuesta = new TasaCambioResponseDto();
                respuesta.Moneda = moneda;
                respuesta.Tasa = fila.Tasa;
                respuesta.FechaConsultada = dia;
                respuesta.FechaTasa = fila.FechaTasa;
                // Si la tasa es de un día anterior al pedido, ese día no hubo tasa.
                respuesta.EsTasaAnterior = fila.FechaTasa.Date < dia;
                return respuesta;
            }

            // No hay tasa: se averigua si la moneda existe para dar el error correcto.
            Dictionary<string, object> parametrosExiste = new Dictionary<string, object>();
            parametrosExiste["@moneda"] = moneda;

            int existe = DbExecutor.Execute(conexion, MonedaQueries.Existe, parametrosExiste)
                .Scalar<int>();

            if (existe > 0)
            {
                // La moneda existe, pero no tiene tasa en esa fecha ni antes.
                throw new TasaNoDisponibleException(moneda);
            }

            throw new MonedaNoEncontradaException(moneda);
        });
    }
}
