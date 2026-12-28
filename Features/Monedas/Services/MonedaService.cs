using Optiplant.Core.Context.Factories;
using Optiplant.Core.Context.Interfaces;
using Optiplant.Core.Services.DataAccess;
using semillero_catalogo_api.Features.Monedas.Dtos;
using semillero_catalogo_api.Features.Monedas.Interfaces;
using semillero_catalogo_api.Features.Monedas.Models;
using semillero_catalogo_api.Features.Monedas.Queries;

namespace semillero_catalogo_api.Features.Monedas.Services;

/// <summary>Escoge la estrategia que aplica a cada moneda; él mismo nunca pregunta qué moneda es.</summary>
public sealed class MonedaService : IMonedaService
{
    private const int DecimalesDinero = 2;

    private readonly IDatabaseContext _contexto;
    private readonly IEnumerable<IEstrategiaTasa> _estrategias;

    public MonedaService(IDatabaseContextFactory fabricaContexto, IEnumerable<IEstrategiaTasa> estrategias)
    {
        _contexto = fabricaContexto.Create();
        _estrategias = estrategias;
    }

    public IReadOnlyList<MonedaResponseDto> Listar()
    {
        Dictionary<string, object> parametros = new Dictionary<string, object>();
        parametros["@base"] = CodigosMoneda.Base;

        return _contexto.Execute(conexion =>
        {
            return DbExecutor.Execute(conexion, MonedaQueries.Disponibles, parametros)
                .Reader()
                .ToListDto<MonedaResponseDto>();
        });
    }

    public TasaCambioResponseDto ObtenerTasa(string moneda, DateTime? fecha)
    {
        // "eur " y "EUR" son la misma moneda.
        string codigo = moneda.Trim().ToUpperInvariant();

        IEstrategiaTasa estrategia = _estrategias.First(candidata => candidata.Aplica(codigo));

        return estrategia.Obtener(codigo, fecha);
    }

    public decimal Convertir(decimal montoEnBase, TasaCambioResponseDto tasa)
    {
        decimal monto = montoEnBase * tasa.Tasa;

        // Redondeo comercial: 2.345 → 2.35.
        return Math.Round(monto, DecimalesDinero, MidpointRounding.AwayFromZero);
    }
}
