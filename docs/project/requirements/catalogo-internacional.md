# Catálogo internacional

> AdventureWorks vende en varios países. Los clientes necesitan ver los productos en su idioma y con el precio en su
> moneda. El equipo comercial necesita controlar qué se vende y a qué precio, sin perder la historia y sin vender por
> debajo del margen mínimo.

## Alcance

**Incluye**

- Ciclo de vida del producto: en venta, fuera de venta y descontinuado.
- Precios con historial, margen mínimo del 15 %, simulación e idempotencia.
- Conversión del precio a otras monedas.
- Ficha del producto por idioma, con respaldo en inglés.
- Reseñas, promedio, distribución y ranking.
- Árbol del catálogo hasta el producto.
- Despliegue en Docker Swarm con varias réplicas, e identificación de la réplica que responde.

**No incluye**

- Buscar y filtrar productos por texto, y la lista de productos sin traducción. Ver el
  [ADR del 2026-12-28](../../decisions/2026-12-28_no-agregar-busqueda-ni-lista-sin-traduccion.md).
- Crear, editar o borrar productos, categorías, traducciones o tasas de cambio.
- Programar un precio para una fecha futura.
- Tablas o columnas nuevas.

## Casos de uso

### UC-1: Sacar un producto de la venta y descontinuarlo

- **Actor:** equipo comercial.
- **Antes:** el producto está en venta.
- **Flujo:** consulta el estado, retira el producto y luego lo descontinúa.
- **Alternativas:** descontinuar uno que sigue en venta responde 409 `PRODUCTO_EN_VENTA`. Uno retirado puede volver a la
  venta; uno descontinuado no (409 `TRANSICION_INVALIDA`).
- **Después:** el producto queda con `SellEndDate` y `DiscontinuedDate`.
- **Datos:** `Product`. Detalle en [CicloVida](../../api/CicloVida.md).

### UC-2: Cambiar un precio

- **Actor:** equipo comercial.
- **Antes:** el producto es terminado y no está descontinuado.
- **Flujo:** simula el precio, lo cambia con un `Idempotency-Key` y consulta el historial.
- **Alternativas:** un precio bajo el margen responde 422 `PRECIO_BAJO_MARGEN`; una fecha que se cruza con otro periodo,
  422 `FECHA_ANTERIOR_A_VIGENCIA`. Si repite la petición con la misma clave, recibe la respuesta guardada.
- **Después:** el periodo anterior queda cerrado y hay uno nuevo vigente.
- **Datos:** `Product`, `ProductListPriceHistory` y `ProductCostHistory`. Detalle en [Precios](../../api/Precios.md).

### UC-3: Ver un producto en otro idioma y otra moneda

- **Actor:** cliente.
- **Flujo:** recorre el árbol, abre la ficha en su idioma y consulta el precio en su moneda.
- **Alternativas:** si no hay traducción, la ficha sale en inglés con `usoRespaldo: true`. Si ese día no hay tasa, se usa
  la anterior más reciente con `esTasaAnterior: true`.
- **Después:** no cambia nada, solo se consulta.
- **Datos:** `Product`, las tablas del árbol, las de descripciones y `CurrencyRate`. Detalle en
  [Catálogo](../../api/Catalogo.md) y [Precios](../../api/Precios.md).

### UC-4: Reseñar un producto

- **Actor:** cliente.
- **Antes:** el producto está en venta.
- **Flujo:** envía su nombre, correo, calificación de 1 a 5 y, si quiere, un comentario.
- **Alternativas:** si ya lo reseñó con ese correo, 409 `RESENA_DUPLICADA`; si el producto no está en venta, 422
  `PRODUCTO_NO_EN_VENTA`.
- **Después:** la reseña cuenta en el promedio, la distribución y el ranking.
- **Datos:** `ProductReview`. Detalle en [Reseñas](../../api/Resenas.md).

El detalle de las tablas está en [docs/db/README.md](../../db/README.md).

## Features relacionadas

- [CicloVida](../../../Features/CicloVida/README.md)
- [Monedas](../../../Features/Monedas/README.md)
- [Precios](../../../Features/Precios/README.md)
- [Reseñas](../../../Features/Resenas/README.md)
- [Catálogo](../../../Features/Catalogo/README.md)

## Diagramas

El flujo de UC-2:

```mermaid
flowchart TD
    A["Cambio de precio con Idempotency-Key"] --> B{"¿La clave ya se usó?"}
    B -->|"sí, con los mismos datos"| C["200: respuesta guardada"]
    B -->|"sí, con otros datos"| D["422: clave reutilizada"]
    B -->|"no"| E{"¿Cumple las 6 reglas?"}
    E -->|"no"| F["422: dice qué regla falló"]
    E -->|"sí"| G["Cierra el periodo vigente y abre el nuevo"]
    G --> H["200: precio cambiado"]
```

El ciclo de vida del producto está en el [README principal](../../../README.md#ciclo-de-vida-del-producto).

## Decisiones

- [Patrón State dentro de `Models/`](../../decisions/2026-12-22_lifecycle-state-pattern-in-models.md)
- [Docker Swarm sobre Docker Desktop](../../decisions/2026-12-27_swarm-en-docker-desktop.md)
- [La base de datos queda fuera del stack](../../decisions/2026-12-27_base-de-datos-fuera-del-stack.md)
- [No agregar búsqueda ni lista de productos sin traducción](../../decisions/2026-12-28_no-agregar-busqueda-ni-lista-sin-traduccion.md)
