namespace semillero_catalogo_api.Features.Resenas.Queries;

internal static class ResenaQueries
{
    /// <summary>El producto, con las dos fechas que deciden su estado (EstadosProducto.Desde).</summary>
    public const string Producto = """
        SELECT
            p.ProductID        AS ProductoId,
            p.Name             AS Nombre,
            p.SellEndDate      AS FinVenta,
            p.DiscontinuedDate AS FechaDescontinuacion
        FROM Production.Product p
        WHERE p.ProductID = @id
        """;

    /// <summary>
    /// Lo mismo que Producto, pero bloqueando el producto hasta el final de la transacción.
    /// Así, si el mismo email manda dos reseñas a la vez, la segunda espera y luego ve que ya existe la primera.
    /// </summary>
    public const string ProductoParaResena = """
        SELECT
            p.ProductID        AS ProductoId,
            p.Name             AS Nombre,
            p.SellEndDate      AS FinVenta,
            p.DiscontinuedDate AS FechaDescontinuacion
        FROM Production.Product p WITH (UPDLOCK, HOLDLOCK)
        WHERE p.ProductID = @id
        """;

    /// <summary>Cuenta las reseñas de ese email para ese producto (0 o 1). SQL Server no distingue mayúsculas al comparar.</summary>
    public const string ExisteResena = """
        SELECT COUNT(1)
        FROM Production.ProductReview
        WHERE ProductID = @id
          AND EmailAddress = @email
        """;

    /// <summary>
    /// Crea la reseña. ReviewDate y ModifiedDate se llenan solos con la fecha actual (DEFAULT de la tabla).
    /// </summary>
    public const string Crear = """
        INSERT INTO Production.ProductReview (ProductID, ReviewerName, EmailAddress, Rating, Comments)
        OUTPUT
            INSERTED.ProductReviewID AS Id,
            INSERTED.ProductID       AS ProductoId,
            INSERTED.ReviewerName    AS Nombre,
            INSERTED.Rating          AS Calificacion,
            INSERTED.Comments        AS Comentario,
            INSERTED.ReviewDate      AS Fecha
        VALUES (@id, @nombre, @email, @calificacion, @comentario)
        """;

    /// <summary>Las reseñas de un producto, de la más nueva a la más vieja.</summary>
    public const string PorProducto = """
        SELECT
            ProductReviewID AS Id,
            ProductID       AS ProductoId,
            ReviewerName    AS Nombre,
            Rating          AS Calificacion,
            Comments        AS Comentario,
            ReviewDate      AS Fecha
        FROM Production.ProductReview
        WHERE ProductID = @id
        ORDER BY ReviewDate DESC, ProductReviewID DESC
        """;

    /// <summary>Cuántas reseñas tiene el producto con cada calificación. Solo salen las calificaciones que tienen al menos una.</summary>
    public const string ConteoPorEstrellas = """
        SELECT
            Rating   AS Calificacion,
            COUNT(1) AS Cantidad
        FROM Production.ProductReview
        WHERE ProductID = @id
        GROUP BY Rating
        """;

    /// <summary>
    /// Los productos con mejor promedio. HAVING filtra después de agrupar: solo los que tienen al menos @minimo reseñas.
    /// El promedio se calcula en decimal: AVG de un int daría un int (5 y 4 → 4 en vez de 4.5).
    /// </summary>
    public const string MejorValorados = """
        SELECT TOP (@top)
            p.ProductID AS ProductoId,
            p.Name      AS Nombre,
            CAST(AVG(CAST(r.Rating AS decimal(5, 2))) AS decimal(5, 2)) AS Promedio,
            COUNT(1)    AS Total
        FROM Production.ProductReview r
        JOIN Production.Product p ON p.ProductID = r.ProductID
        GROUP BY p.ProductID, p.Name
        HAVING COUNT(1) >= @minimo
        ORDER BY Promedio DESC, Total DESC, p.ProductID
        """;
}
