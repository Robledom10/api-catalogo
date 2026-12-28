# Base de datos

La API usa AdventureWorks en SQL Server. **No crea tablas ni columnas**: el reto se resuelve con lo que ya existe, así
que no hay migraciones ni carpeta `migrations/`.

En desarrollo uso `AdventureWorks2019` en el SQL Server de mi PC. El reto menciona la versión 2017 del ambiente de
desarrollo; para cambiar de base solo hay que cambiar la cadena de conexión (`Database__Default__ConnectionString`).

El esquema de las tablas que se usan está en [schema.dbml](schema.dbml), que se puede ver en
[dbdiagram.io](https://dbdiagram.io). Solo tiene las columnas que la API lee o escribe.

## 1. Tablas

| Tabla | Para qué la usa el negocio | Uso | Feature |
|---|---|---|---|
| `Production.Product` | Lo que se vende: sus fechas dicen si está en venta y su `ListPrice` es el precio actual | Lee y escribe | Todas menos Monedas |
| `Production.ProductListPriceHistory` | La historia de precios de cada producto | Lee y escribe | Precios |
| `Production.ProductCostHistory` | El costo vigente en cada fecha, para revisar el margen | Lee | Precios |
| `Production.ProductReview` | Las opiniones de los clientes | Lee y escribe | Reseñas |
| `Production.ProductCategory` | Primer nivel del catálogo | Lee | Catálogo |
| `Production.ProductSubcategory` | Segundo nivel del catálogo | Lee | Catálogo |
| `Production.ProductModel` | Tercer nivel: agrupa los productos que comparten descripción | Lee | Catálogo |
| `Production.ProductDescription` | El texto que describe un modelo en un idioma | Lee | Catálogo |
| `Production.ProductModelProductDescriptionCulture` | Dice qué descripción tiene cada modelo en cada idioma | Lee | Catálogo |
| `Production.Culture` | Los idiomas que existen | Lee | Catálogo |
| `Sales.Currency` | Las monedas que existen | Lee | Monedas |
| `Sales.CurrencyRate` | Cuánto vale el dólar en otra moneda cada día | Lee | Monedas |

## 2. Relaciones

| Desde | Hacia | Por qué |
|---|---|---|
| `ProductSubcategory.ProductCategoryID` | `ProductCategory` | Cada subcategoría está en una categoría |
| `Product.ProductSubcategoryID` | `ProductSubcategory` | Ubica el producto en el árbol. Es `NULL` en los componentes |
| `Product.ProductModelID` | `ProductModel` | De aquí sale la descripción. Puede ser `NULL` |
| `ProductListPriceHistory.ProductID` | `Product` | Un producto tiene muchos periodos de precio |
| `ProductCostHistory.ProductID` | `Product` | Un producto tiene muchos periodos de costo |
| `ProductReview.ProductID` | `Product` | Un producto tiene muchas reseñas |
| `ProductModelProductDescriptionCulture` | `ProductModel`, `ProductDescription`, `Culture` | Une un modelo, un texto y un idioma |
| `CurrencyRate.FromCurrencyCode` y `ToCurrencyCode` | `Currency` | De qué moneda a cuál es la tasa |

## 3. Transacciones

### Cambio de precio: escribe en dos tablas

- **Feature:** [Precios](../../Features/Precios/README.md), en `CambioPrecioService`.
- **Orden:**
  1. Lee el producto con `UPDLOCK, HOLDLOCK` y revisa las 6 reglas.
  2. `UPDATE ProductListPriceHistory`: cierra el periodo vigente.
  3. `INSERT ProductListPriceHistory`: abre el periodo nuevo.
  4. `UPDATE Product`: guarda el precio actual en `ListPrice`.
- **Por qué va todo junto:** si fallara a la mitad, el producto podría quedar sin periodo vigente, o con un precio
  actual distinto al de su historial.
- **Aislamiento:** el normal de SQL Server. El bloqueo del producto hace que un segundo cambio espere al primero.

```mermaid
sequenceDiagram
    participant S as CambioPrecioService
    participant P as Product
    participant H as ProductListPriceHistory
    S->>P: SELECT con UPDLOCK, HOLDLOCK
    P-->>S: precio, costo y última fecha
    S->>S: revisa las 6 reglas
    alt todas se cumplen
        S->>H: UPDATE cierra el periodo vigente
        S->>H: INSERT abre el periodo nuevo
        S->>P: UPDATE ListPrice
        S->>S: COMMIT
    else una regla falla
        S->>S: ROLLBACK, no se guarda nada
    end
```

### Transacciones de una sola tabla

- **Retiro, reingreso y descontinuación** (CicloVida): bloquean el producto, revisan su estado y actualizan sus fechas.
- **Crear reseña** (Reseñas): bloquea el producto para que dos peticiones con el mismo correo no creen dos reseñas.

## Datos que no están en SQL Server

Las claves de `Idempotency-Key` se guardan en Redis por 24 horas. Ver
[Precios](../../Features/Precios/README.md#idempotencia-patrón-decorator).

## Decisiones

- [La base de datos queda fuera del stack de Swarm](../decisions/2026-12-27_base-de-datos-fuera-del-stack.md)
