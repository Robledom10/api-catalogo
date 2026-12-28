namespace semillero_catalogo_api.Features.Precios.Dtos;

/// <summary>Resultado de un cambio de precio, o de su simulación.</summary>
public sealed class CambioPrecioResponseDto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public decimal PrecioAnterior { get; set; }
    public decimal PrecioNuevo { get; set; }

    public DateTime Desde { get; set; }

    /// <summary>Último día del periodo que se cerró (el día antes de Desde). Es null si no había periodo abierto.</summary>
    public DateTime? PeriodoAnteriorHasta { get; set; }

    /// <summary>Costo vigente en Desde, con el que se revisó el margen.</summary>
    public decimal Costo { get; set; }

    public decimal PrecioMinimo { get; set; }

    /// <summary>True si fue una simulación: no se guardó nada.</summary>
    public bool EsSimulacion { get; set; }

    /// <summary>True si la Idempotency-Key ya se había usado y esta es la respuesta guardada del primer intento.</summary>
    public bool Repetida { get; set; }
}
