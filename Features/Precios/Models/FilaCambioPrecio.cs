namespace semillero_catalogo_api.Features.Precios.Models;

/// <summary>Fila que devuelve PrecioQueries.ProductoParaCambio: todo lo que necesitan las validaciones de un cambio de precio.</summary>
public sealed class FilaCambioPrecio
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = default!;
    public decimal PrecioActual { get; set; }

    /// <summary>Costo vigente en la fecha en que empieza el precio nuevo.</summary>
    public decimal Costo { get; set; }

    public bool EsTerminado { get; set; }
    public DateTime? FechaDescontinuacion { get; set; }

    /// <summary>Último día que ya tiene precio en el historial. Es null si el producto no tiene historial.</summary>
    public DateTime? UltimaFechaConPrecio { get; set; }

    /// <summary>True si hay un periodo sin fecha de fin (el vigente), que habrá que cerrar.</summary>
    public bool TienePeriodoAbierto { get; set; }
}
