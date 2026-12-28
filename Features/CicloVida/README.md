# Ciclo de vida

Controla en qué estado está cada producto y a qué estados puede pasar: en venta, fuera de venta o descontinuado. El
estado no se guarda en una columna, se deduce de dos fechas de `Production.Product`:

- `EN_VENTA`: `SellEndDate` y `DiscontinuedDate` vacías.
- `FUERA_DE_VENTA`: `SellEndDate` con fecha y `DiscontinuedDate` vacía.
- `DESCONTINUADO`: `DiscontinuedDate` con fecha.

Un producto en venta no se puede descontinuar directamente (primero se retira), y uno descontinuado ya no cambia.

```mermaid
stateDiagram-v2
    [*] --> EN_VENTA
    EN_VENTA --> FUERA_DE_VENTA : retiro
    FUERA_DE_VENTA --> EN_VENTA : reingreso
    FUERA_DE_VENTA --> DESCONTINUADO : descontinuacion
    DESCONTINUADO --> [*]
```

Es parte del [requerimiento del catálogo internacional](../../docs/project/requirements/catalogo-internacional.md).

## Endpoints

Detalle en [docs/api/CicloVida.md](../../docs/api/CicloVida.md).

- `GET /api/v1/productos/{id}/ciclo-vida`: estado y transiciones permitidas.
- `POST /api/v1/productos/{id}/retiro`: en venta → fuera de venta.
- `POST /api/v1/productos/{id}/reingreso`: fuera de venta → en venta.
- `POST /api/v1/productos/{id}/descontinuacion`: fuera de venta → descontinuado.
- `GET /api/v1/catalogo/ciclo-vida`: cuántos productos hay en cada estado.

```bash
TOKEN=$(bash scripts/token.sh)
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/680/ciclo-vida
```

```json
{
  "success": true,
  "result": {
    "productoId": 680,
    "nombre": "HL Road Frame - Black, 58",
    "estado": "EN_VENTA",
    "inicioVenta": "2008-04-30T00:00:00",
    "finVenta": null,
    "fechaDescontinuacion": null,
    "transicionesPermitidas": ["FUERA_DE_VENTA"]
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

## Errores

| HTTP | Código | Cuándo |
|---|---|---|
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 409 | `PRODUCTO_EN_VENTA` | Se pide descontinuar un producto que sigue en venta |
| 409 | `TRANSICION_INVALIDA` | El estado actual no permite esa acción, por ejemplo reingresar uno que ya está en venta |

## Cómo funciona

Usé el patrón **State**. Cada estado es una clase: `EstadoProducto` prohíbe todas las acciones y cada estado
(`EstadoEnVenta`, `EstadoFueraDeVenta`, `EstadoDescontinuado`) sobrescribe solo las que permite. El servicio no
pregunta en qué estado está el producto, le pide la acción al estado, y si no se puede, el estado lanza la excepción.
Así no hay `if` por estado repetidos en cada acción.

Las clases de estado están en `Models/` aunque tienen lógica. Lo explico en el
[ADR del 2026-12-22](../../docs/decisions/2026-12-22_lifecycle-state-pattern-in-models.md).

Un cambio de estado se hace en una transacción: se lee el producto con `UPDLOCK, HOLDLOCK` para que dos peticiones no
lo cambien a la vez, se le pide la acción al estado, se hace el `UPDATE` y se confirma. La transacción es manual porque
`DbExecutor.HandleTransaction` envuelve las excepciones de negocio y se perdería su código de error.

El retiro pone `SellEndDate` en la fecha actual; el reingreso la vacía y renueva `SellStartDate`; la descontinuación
pone `DiscontinuedDate`.
