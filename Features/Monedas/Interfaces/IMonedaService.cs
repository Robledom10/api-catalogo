using semillero_catalogo_api.Features.Monedas.Dtos;

namespace semillero_catalogo_api.Features.Monedas.Interfaces;

public interface IMonedaService
{
    /// <summary>Monedas en las que se puede cotizar, con su tasa más reciente.</summary>
    IReadOnlyList<MonedaResponseDto> Listar();

    /// <summary>Tasa de la moneda en la fecha, o la más reciente anterior.</summary>
    TasaCambioResponseDto ObtenerTasa(string moneda, DateTime? fecha);

    /// <summary>Convierte un monto que está en la moneda base, redondeado a dos decimales.</summary>
    decimal Convertir(decimal montoEnBase, TasaCambioResponseDto tasa);
}
