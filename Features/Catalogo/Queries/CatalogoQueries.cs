namespace semillero_catalogo_api.Features.Catalogo.Queries;

internal static class CatalogoQueries
{
    /// <summary>
    /// Una fila por producto, con su categoría, subcategoría y modelo: las hojas del árbol.
    /// Trae también los que no están en venta; las dos fechas dicen el estado de cada uno (EstadosProducto.Desde).
    /// Los componentes no salen: no tienen subcategoría.
    /// </summary>
    public const string ProductosDelArbol = """
        SELECT
            c.ProductCategoryID    AS CategoriaId,
            c.Name                 AS Categoria,
            s.ProductSubcategoryID AS SubcategoriaId,
            s.Name                 AS Subcategoria,
            m.ProductModelID       AS ModeloId,
            m.Name                 AS Modelo,
            p.ProductID            AS ProductoId,
            p.Name                 AS Producto,
            p.ListPrice            AS Precio,
            p.SellEndDate          AS FinVenta,
            p.DiscontinuedDate     AS FechaDescontinuacion
        FROM Production.Product p
        JOIN Production.ProductSubcategory s ON s.ProductSubcategoryID = p.ProductSubcategoryID
        JOIN Production.ProductCategory c    ON c.ProductCategoryID = s.ProductCategoryID
        JOIN Production.ProductModel m       ON m.ProductModelID = p.ProductModelID
        ORDER BY c.Name, s.Name, m.Name, p.Name
        """;

    /// <summary>
    /// La ficha del producto. LEFT JOIN porque los componentes no tienen subcategoría ni modelo:
    /// con JOIN normal esos productos no saldrían.
    /// </summary>
    public const string Producto = """
        SELECT
            p.ProductID         AS ProductoId,
            p.Name              AS Nombre,
            p.ProductNumber     AS Numero,
            p.Color             AS Color,
            p.FinishedGoodsFlag AS Terminado,
            p.ListPrice         AS Precio,
            p.SellEndDate       AS FinVenta,
            p.DiscontinuedDate  AS FechaDescontinuacion,
            c.Name              AS Categoria,
            s.Name              AS Subcategoria,
            m.ProductModelID    AS ModeloId,
            m.Name              AS Modelo
        FROM Production.Product p
        LEFT JOIN Production.ProductSubcategory s ON s.ProductSubcategoryID = p.ProductSubcategoryID
        LEFT JOIN Production.ProductCategory c    ON c.ProductCategoryID = s.ProductCategoryID
        LEFT JOIN Production.ProductModel m       ON m.ProductModelID = p.ProductModelID
        WHERE p.ProductID = @id
        """;

    /// <summary>
    /// Revisa que el idioma exista. CultureID es nchar(6): en la base 'es' se guarda como 'es    ', por eso RTRIM.
    /// El idioma "invariante" (CultureID vacío) no cuenta como idioma.
    /// </summary>
    public const string Idioma = """
        SELECT
            RTRIM(c.CultureID) AS Idioma,
            c.Name             AS Nombre,
            0                  AS ModelosTraducidos
        FROM Production.Culture c
        WHERE c.CultureID = @idioma
          AND RTRIM(c.CultureID) <> ''
        """;

    /// <summary>La descripción del modelo en el idioma pedido y en el de respaldo (0, 1 o 2 filas).</summary>
    public const string Descripciones = """
        SELECT
            RTRIM(x.CultureID) AS Idioma,
            d.Description      AS Descripcion
        FROM Production.ProductModelProductDescriptionCulture x
        JOIN Production.ProductDescription d ON d.ProductDescriptionID = x.ProductDescriptionID
        WHERE x.ProductModelID = @modelo
          AND x.CultureID IN (@idioma, @respaldo)
        """;

    /// <summary>
    /// Cuántos modelos tienen descripción en cada idioma. LEFT JOIN para que salgan también
    /// los idiomas sin ninguna traducción (con 0), como el español.
    /// </summary>
    public const string Cobertura = """
        SELECT
            RTRIM(c.CultureID)               AS Idioma,
            c.Name                           AS Nombre,
            COUNT(DISTINCT x.ProductModelID) AS ModelosTraducidos
        FROM Production.Culture c
        LEFT JOIN Production.ProductModelProductDescriptionCulture x ON x.CultureID = c.CultureID
        WHERE RTRIM(c.CultureID) <> ''
        GROUP BY c.CultureID, c.Name
        ORDER BY ModelosTraducidos DESC, Idioma
        """;
}
