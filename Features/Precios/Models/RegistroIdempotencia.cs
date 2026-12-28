using semillero_catalogo_api.Features.Precios.Dtos;

namespace semillero_catalogo_api.Features.Precios.Models;

/// <summary>Lo que se guarda en Redis por cada Idempotency-Key.</summary>
public sealed class RegistroIdempotencia
{
    public const string EnProceso = "EN_PROCESO";
    public const string Terminado = "TERMINADO";

    /// <summary>Resumen de la petición (producto, precio y fecha). Sirve para saber si reusaron la clave con otros datos.</summary>
    public string Huella { get; set; } = default!;

    /// <summary>EN_PROCESO mientras se cambia el precio; TERMINADO cuando ya hay respuesta.</summary>
    public string Estado { get; set; } = default!;

    /// <summary>La respuesta del primer intento. Es null mientras está EN_PROCESO.</summary>
    public CambioPrecioResponseDto? Respuesta { get; set; }
}
