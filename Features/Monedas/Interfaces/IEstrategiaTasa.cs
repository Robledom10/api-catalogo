using semillero_catalogo_api.Features.Monedas.Dtos;

namespace semillero_catalogo_api.Features.Monedas.Interfaces;

/// <summary>Patrón Strategy: una forma de obtener la tasa de una moneda.</summary>
public interface IEstrategiaTasa
{
    /// <summary>Dice si esta estrategia sabe resolver esa moneda.</summary>
    /// <param name="moneda">Código ISO en mayúsculas.</param>
    bool Aplica(string moneda);

    /// <summary>Devuelve la tasa de la moneda en la fecha.</summary>
    /// <param name="moneda">Código ISO en mayúsculas.</param>
    /// <param name="fecha">Día a consultar; si es null, es hoy.</param>
    TasaCambioResponseDto Obtener(string moneda, DateTime? fecha);
}
