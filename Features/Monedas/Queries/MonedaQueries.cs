namespace semillero_catalogo_api.Features.Monedas.Queries;

internal static class MonedaQueries
{
    /// <summary>Cuenta si el código de moneda existe: devuelve 0 o 1.</summary>
    public const string Existe = "SELECT COUNT(1) FROM Sales.Currency WHERE CurrencyCode = @moneda";

    /// <summary>
    /// La tasa del día pedido o, si ese día no tiene, la más reciente anterior.
    /// </summary>
    public const string TasaDelDiaOAnterior = """
        SELECT TOP (1)
            EndOfDayRate     AS Tasa,
            CurrencyRateDate AS FechaTasa
        FROM Sales.CurrencyRate
        WHERE FromCurrencyCode = @base
          AND ToCurrencyCode   = @moneda
          AND CurrencyRateDate <= @fecha
        ORDER BY CurrencyRateDate DESC
        """;

    /// <summary>
    /// Parte 1: cada moneda con su tasa más reciente (la de la fecha más alta, MAX).
    /// Parte 2 (UNION ALL): se agrega el dólar, que no tiene tasa porque vale 1.
    /// </summary>
    public const string Disponibles = """
        SELECT
            c.CurrencyCode     AS Codigo,
            c.Name             AS Nombre,
            r.EndOfDayRate     AS Tasa,
            r.CurrencyRateDate AS FechaTasa
        FROM Sales.CurrencyRate r
        JOIN Sales.Currency c ON c.CurrencyCode = r.ToCurrencyCode
        WHERE r.FromCurrencyCode = @base
          AND r.ToCurrencyCode  <> @base   -- la base trae una tasa USD → USD: el dólar se agrega en la parte 2
          AND r.CurrencyRateDate = (SELECT MAX(x.CurrencyRateDate)
                                    FROM Sales.CurrencyRate x
                                    WHERE x.FromCurrencyCode = @base
                                      AND x.ToCurrencyCode   = r.ToCurrencyCode)

        UNION ALL

        SELECT CurrencyCode, Name, 1, NULL
        FROM Sales.Currency
        WHERE CurrencyCode = @base

        ORDER BY Codigo
        """;
}
