using semillero_catalogo_api.Shared;

namespace semillero_catalogo_api.Features.CicloVida.Queries;

internal static class CicloVidaQueries
{
    private const string Columnas = "SELECT p.ProductID AS ProductoId, p.Name AS Nombre, p.SellStartDate AS InicioVenta, " +
    "p.SellEndDate AS FinVenta, p.DiscontinuedDate AS FechaDescontinuacion FROM Production.Product p";

    public const string PorId = Columnas + " WHERE p.ProductID = @id";

    /// <summary>Bloquea la fila hasta el final de la transacción, para que dos peticiones no cambien el mismo producto a la vez.</summary>
    public const string PorIdParaActualizar = Columnas + " WITH (UPDLOCK, HOLDLOCK) WHERE p.ProductID = @id";

    public const string Retirar = "UPDATE Production.Product SET SellEndDate = GETDATE(), ModifiedDate = GETDATE() WHERE ProductID = @id";

    public const string Reingresar = "UPDATE Production.Product SET SellStartDate = GETDATE(), SellEndDate = NULL, ModifiedDate = GETDATE() WHERE ProductID = @id";

    public const string Descontinuar = "UPDATE Production.Product SET DiscontinuedDate = GETDATE(), ModifiedDate = GETDATE() WHERE ProductID = @id";

    /// <summary>
    /// Agrupa los productos por estado (GROUP BY) y cuenta: el total, los terminados (FinishedGoodsFlag = 1)
    /// y los componentes (FinishedGoodsFlag = 0). El estado se calcula con la misma regla de EstadosProducto.
    /// </summary>
    public const string Resumen = $"""
        SELECT
            {EstadosProducto.ExpresionSql} AS Estado,
            COUNT(1) AS Total,
            SUM(CASE WHEN p.FinishedGoodsFlag = 1 THEN 1 ELSE 0 END) AS Terminados,
            SUM(CASE WHEN p.FinishedGoodsFlag = 0 THEN 1 ELSE 0 END) AS Componentes
        FROM Production.Product p
        GROUP BY {EstadosProducto.ExpresionSql}
        ORDER BY Estado
        """;
}
