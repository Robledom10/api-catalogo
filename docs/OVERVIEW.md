# Visión general del catálogo internacional

Cómo está construido el proyecto por dentro. Para correrlo, desplegarlo y probarlo, ver el [README](../README.md).

## Qué es

Una API en .NET 10 sobre AdventureWorks que maneja el catálogo de productos: ciclo de vida, precios, monedas, idiomas,
reseñas y el árbol de categorías. De Optiplant.Core uso la autenticación JWT, el formato de respuesta (`Results<T>`), el
acceso a la base (`IDatabaseContextFactory` y `DbExecutor`) y el manejo global de errores. No crea tablas ni columnas.

## Las features

Cada carpeta de `Features/` es una parte completa de la funcionalidad, con su controller, servicio, consultas SQL y
README.

```mermaid
flowchart TB
    cv["CicloVida<br/>(State)"]
    mo["Monedas<br/>(Strategy)"]
    pr["Precios<br/>(Chain of Responsibility + Decorator)"]
    re["Resenas"]
    ca["Catalogo<br/>(Composite)"]

    pr -->|"convierte con IMonedaService"| mo
    ca -->|"reutiliza EstadosProducto.Desde"| cv
    pr -.->|"lee las mismas dos fechas"| cv
    re -.->|"lee las mismas dos fechas"| cv
    pr -.->|"idempotencia"| redis[("Redis")]
```

- [CicloVida](../Features/CicloVida/README.md): 5 endpoints.
- [Monedas](../Features/Monedas/README.md): 2 endpoints.
- [Precios](../Features/Precios/README.md): 6 endpoints.
- [Resenas](../Features/Resenas/README.md): 4 endpoints.
- [Catalogo](../Features/Catalogo/README.md): 4 endpoints.
- [Health](../Features/Health/README.md): `/health/live` y `/health/ready`, sin token.

Todas siguen el mismo camino: el controller valida la entrada con atributos (`[Range]`, `[StringLength]`,
`[Required]`) y llama al servicio por su interfaz; el servicio aplica las reglas y ejecuta las consultas de `Queries/`
con `DbExecutor`, siempre con parámetros; las filas de la base llegan a `Models/` y la respuesta sale en un DTO. Si una
regla falla, el servicio lanza una excepción de `Exceptions/`. Cada feature registra sus servicios en su
`<Feature>Extensions.cs`.

## Las tablas que se usan

El detalle de cada tabla y de las transacciones está en [db/README.md](db/README.md).

```mermaid
erDiagram
    ProductCategory ||--o{ ProductSubcategory : "tiene"
    ProductSubcategory ||--o{ Product : "agrupa"
    ProductModel ||--o{ Product : "es modelo de"
    Product ||--o{ ProductListPriceHistory : "periodos de precio"
    Product ||--o{ ProductCostHistory : "periodos de costo"
    Product ||--o{ ProductReview : "reseñas"
    ProductModel ||--o{ ProductModelProductDescriptionCulture : "descripciones"
    ProductDescription ||--o{ ProductModelProductDescriptionCulture : "texto"
    Culture ||--o{ ProductModelProductDescriptionCulture : "idioma"
    Currency ||--o{ CurrencyRate : "tasas"
```

- `Production.Product`: el producto. Su estado sale de `SellEndDate` y `DiscontinuedDate`.
- `ProductListPriceHistory` y `ProductCostHistory`: los periodos de precio y de costo.
- `ProductReview`: las reseñas.
- `ProductCategory`, `ProductSubcategory` y `ProductModel`: los niveles del árbol.
- `ProductDescription`, `ProductModelProductDescriptionCulture` y `Culture`: las descripciones por idioma.
- `Sales.Currency` y `Sales.CurrencyRate`: monedas y tasas.

El estado del producto no se guarda: se calcula con las dos fechas. Catálogo usa la misma regla de CicloVida
(`EstadosProducto.Desde`), y Precios y Reseñas leen las mismas fechas en sus consultas, así que todas ven el mismo estado. El diagrama de estados
está en [CicloVida](../Features/CicloVida/README.md).

## El camino de una petición

```mermaid
sequenceDiagram
    participant C as Cliente
    participant O as UseOptiplantCore
    participant S as ServidoPorMiddleware
    participant R as ReglaNegocioMiddleware
    participant K as Controller + Service

    C->>O: petición con JWT y Origin
    O->>O: valida Origin y token (si falla: 601)
    O->>S: sigue
    S->>R: guarda la respuesta en memoria
    R->>K: llama al endpoint
    K-->>R: Results<T>, o una excepción de regla
    R-->>S: convierte la excepción en 404/409/422
    S-->>C: agrega X-Served-By-* y "servedBy" al final
```

`ReglaNegocioMiddleware` existe porque el manejador de errores de Optiplant convierte cualquier excepción en "Error
inesperado". Este middleware atrapa solo las excepciones de reglas de negocio y responde con su código HTTP.
`ServidoPorMiddleware` solo actúa en `/api` y agrega qué réplica respondió, para ver el balanceo en Swarm.

## Despliegue

La API corre en Docker Swarm con varias réplicas y Redis compartido; SQL Server queda fuera del stack. Los comandos y
los resultados de las pruebas están en el [README](../README.md#desplegar-en-docker-swarm).

- [Docker Swarm sobre Docker Desktop](decisions/2026-12-27_swarm-en-docker-desktop.md)
- [La base de datos queda fuera del stack](decisions/2026-12-27_base-de-datos-fuera-del-stack.md)
