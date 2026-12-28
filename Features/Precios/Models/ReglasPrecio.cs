namespace semillero_catalogo_api.Features.Precios.Models;

/// <summary>Números fijos y cálculos de las reglas de precios. Están aquí para no repetirlos en el código.</summary>
public static class ReglasPrecio
{
    /// <summary>El precio debe ser al menos el costo más un 15 %.</summary>
    public const decimal MargenMinimoPorcentaje = 15m;

    /// <summary>
    /// Precio más bajo permitido: el costo más el porcentaje, redondeado hacia ARRIBA al centavo.
    /// Ejemplo: costo 100 y porcentaje 15 → 100 * (1 + 15 / 100) = 115.
    /// Si diera 115.001, el mínimo sería 115.01: redondeando normal quedaría 115.00 y se aceptaría un precio que no cumple.
    /// </summary>
    public static decimal CalcularPrecioMinimo(decimal costo, decimal porcentaje)
    {
        decimal minimoExacto = costo * (1 + porcentaje / 100);
        return Math.Ceiling(minimoExacto * 100) / 100;
    }
}
