namespace semillero_catalogo_api.Features.Precios.Models;

/// <summary>Los datos que recibe cada validación de la cadena: el producto como está en la base y el cambio que se pide.</summary>
public sealed class ContextoCambioPrecio
{
    public FilaCambioPrecio Producto { get; set; } = default!;
    public decimal PrecioNuevo { get; set; }

    /// <summary>Día en que empieza el precio nuevo, sin hora.</summary>
    public DateTime Desde { get; set; }

    /// <summary>Hoy, sin hora.</summary>
    public DateTime Hoy { get; set; }
}
