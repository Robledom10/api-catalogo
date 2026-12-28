namespace semillero_catalogo_api.Features.Catalogo.Models;

/// <summary>
/// Hoja del árbol: un producto (por ejemplo "Mountain-200 Black, 38").
/// Es un solo producto, así que cuenta 1 si está en venta y 0 si no, y su precio es a la vez el mínimo y el máximo.
/// </summary>
public sealed class HojaProducto : NodoCatalogo
{
    private readonly bool _enVenta;
    private readonly decimal _precio;

    public HojaProducto(int id, string nombre, bool enVenta, decimal precio)
        : base(id, nombre, NivelesCatalogo.Producto)
    {
        _enVenta = enVenta;
        _precio = precio;
    }

    public override int ContarEnVenta()
    {
        if (_enVenta)
        {
            return 1;
        }

        return 0;
    }

    /// <summary>null si no está en venta: así su precio no cuenta en los niveles de arriba.</summary>
    public override decimal? PrecioMinimo()
    {
        if (_enVenta)
        {
            return _precio;
        }

        return null;
    }

    public override decimal? PrecioMaximo()
    {
        // Con un solo precio, el máximo es el mismo que el mínimo.
        return PrecioMinimo();
    }
}
