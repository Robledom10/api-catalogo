namespace semillero_catalogo_api.Shared;

/// <summary>
/// Los tres estados del ciclo de vida. No se guardan en ninguna columna: se deducen de dos fechas del producto.
/// </summary>
public static class EstadosProducto
{
    public const string EnVenta = "EN_VENTA";
    public const string FueraDeVenta = "FUERA_DE_VENTA";
    public const string Descontinuado = "DESCONTINUADO";

    /// <summary>La misma regla que <see cref="Desde"/>, escrita en SQL. Necesita el alias <c>p</c> para Production.Product.</summary>
    public const string ExpresionSql = $"CASE WHEN p.DiscontinuedDate IS NOT NULL THEN '{Descontinuado}' " + $"WHEN p.SellEndDate IS NOT NULL THEN '{FueraDeVenta}' ELSE '{EnVenta}' END";

    /// <summary>Deduce el estado: con fecha de descontinuación está descontinuado; con fin de venta, fuera de venta.</summary>
    public static string Desde(DateTime? finVenta, DateTime? fechaDescontinuacion)
    {
        if (fechaDescontinuacion is not null)
        {
            return Descontinuado;
        }

        if (finVenta is not null)
        {
            return FueraDeVenta;
        }

        return EnVenta;
    }
}
