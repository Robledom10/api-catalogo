namespace semillero_catalogo_api.Features.Precios.Queries;

internal static class PrecioQueries
{
    /// <summary>
    /// El costo vigente de un producto en @fecha: el último periodo de ProductCostHistory que empezó ese día o antes.
    /// COALESCE(a, b) devuelve b cuando a es NULL: si el producto no tiene historial de costos, se usa el de Production.Product.
    /// Espera que la tabla Production.Product tenga el alias "p".
    /// </summary>
    private const string CostoEnFecha = """
        COALESCE(
            (SELECT TOP (1) c.StandardCost
             FROM Production.ProductCostHistory c
             WHERE c.ProductID = p.ProductID
               AND c.StartDate <= @fecha
             ORDER BY c.StartDate DESC),
            p.StandardCost)
        """;

    /// <summary>Un producto con su precio actual y su costo vigente en @fecha.</summary>
    public const string Producto = $"""
        SELECT
            p.ProductID         AS ProductoId,
            p.Name              AS Nombre,
            p.ListPrice         AS Precio,
            {CostoEnFecha}      AS Costo,
            p.FinishedGoodsFlag AS EsTerminado
        FROM Production.Product p
        WHERE p.ProductID = @id
        """;

    /// <summary>Todos los productos terminados que están en venta, con su costo vigente en @fecha.</summary>
    public const string ProductosEnVenta = $"""
        SELECT
            p.ProductID         AS ProductoId,
            p.Name              AS Nombre,
            p.ListPrice         AS Precio,
            {CostoEnFecha}      AS Costo,
            p.FinishedGoodsFlag AS EsTerminado
        FROM Production.Product p
        WHERE p.FinishedGoodsFlag = 1
          AND p.SellEndDate IS NULL
          AND p.DiscontinuedDate IS NULL
        ORDER BY p.ProductID
        """;

    /// <summary>Los periodos de precio de un producto, del más nuevo al más viejo.</summary>
    public const string Periodos = """
        SELECT
            StartDate AS Desde,
            EndDate   AS Hasta,
            ListPrice AS Precio
        FROM Production.ProductListPriceHistory
        WHERE ProductID = @id
        ORDER BY StartDate DESC
        """;

    /// <summary>
    /// El precio que valía en @fecha: el periodo que empezó ese día o antes y que no había terminado.
    /// EndDate es el último día del periodo (incluido), por eso se compara con >=.
    /// </summary>
    public const string PrecioEnFecha = """
        SELECT ListPrice
        FROM Production.ProductListPriceHistory
        WHERE ProductID = @id
          AND StartDate <= @fecha
          AND (EndDate IS NULL OR EndDate >= @fecha)
        """;

    /// <summary>
    /// Todo lo que necesitan las validaciones de un cambio de precio. @fecha es el día en que empieza el precio nuevo.
    /// WITH (UPDLOCK, HOLDLOCK) bloquea el producto hasta el final de la transacción:
    /// si llegan dos cambios del mismo producto a la vez, el segundo espera a que termine el primero.
    /// UltimaFechaConPrecio: en cada periodo se toma su fin, o su inicio si sigue abierto, y se queda con la mayor.
    /// </summary>
    public const string ProductoParaCambio = $"""
        SELECT
            p.ProductID         AS ProductoId,
            p.Name              AS Nombre,
            p.ListPrice         AS PrecioActual,
            {CostoEnFecha}      AS Costo,
            p.FinishedGoodsFlag AS EsTerminado,
            p.DiscontinuedDate  AS FechaDescontinuacion,
            (SELECT MAX(COALESCE(h.EndDate, h.StartDate))
             FROM Production.ProductListPriceHistory h
             WHERE h.ProductID = p.ProductID) AS UltimaFechaConPrecio,
            CAST(CASE WHEN EXISTS (SELECT 1
                                   FROM Production.ProductListPriceHistory h
                                   WHERE h.ProductID = p.ProductID AND h.EndDate IS NULL)
                      THEN 1 ELSE 0 END AS bit) AS TienePeriodoAbierto
        FROM Production.Product p WITH (UPDLOCK, HOLDLOCK)
        WHERE p.ProductID = @id
        """;

    /// <summary>Cierra el periodo vigente: termina el día antes de que empiece el precio nuevo (así no se cruzan).</summary>
    public const string CerrarPeriodoVigente = """
        UPDATE Production.ProductListPriceHistory
        SET EndDate = DATEADD(DAY, -1, @desde),
            ModifiedDate = GETDATE()
        WHERE ProductID = @id
          AND EndDate IS NULL
        """;

    /// <summary>Abre el periodo nuevo, sin fecha de fin (queda vigente).</summary>
    public const string AbrirPeriodo = """
        INSERT INTO Production.ProductListPriceHistory (ProductID, StartDate, EndDate, ListPrice, ModifiedDate)
        VALUES (@id, @desde, NULL, @precio, GETDATE())
        """;

    /// <summary>Guarda el precio nuevo como precio actual del producto.</summary>
    public const string ActualizarPrecioActual = """
        UPDATE Production.Product
        SET ListPrice = @precio,
            ModifiedDate = GETDATE()
        WHERE ProductID = @id
        """;
}
