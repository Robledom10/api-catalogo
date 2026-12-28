# API de Ciclo de vida

Permite saber en qué estado está un producto (en venta, fuera de venta o descontinuado) y cambiarlo, respetando el
orden En venta → Fuera de venta → Descontinuado.

Implementación y patrón de diseño: [Features/CicloVida/README.md](../../Features/CicloVida/README.md).

## Endpoints

### `GET /api/v1/productos/{id}/ciclo-vida`

- **Auth:** `[Authorize]`
- **Resumen:** muestra el estado de un producto y las transiciones que permite.
- **Necesidad:** saber si un producto se puede vender, retirar o descontinuar antes de intentarlo.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `id` | ruta | int | Sí | `ProductID` de `Production.Product` |

**Respuesta:** `Response<CicloVidaResponseDto>`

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

| Campo | Significado |
|---|---|
| `estado` | `EN_VENTA`, `FUERA_DE_VENTA` o `DESCONTINUADO` |
| `transicionesPermitidas` | Estados a los que puede pasar desde el actual; vacío si está descontinuado |

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 404 | - | `id` no es un número |
| 601 | - | Falta el token o no es válido |

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/680/ciclo-vida
```

### `POST /api/v1/productos/{id}/retiro`

- **Auth:** `[Authorize]`
- **Resumen:** saca un producto de venta.
- **Necesidad:** dejar de vender un producto sin perderlo: después puede volver a la venta o descontinuarse.

**Request:** `id` en la ruta, sin cuerpo.

**Respuesta:** `Response<CicloVidaResponseDto>` con `estado: "FUERA_DE_VENTA"`, `finVenta` con la fecha actual y
`message: "Producto fuera de venta."`.

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 409 | `TRANSICION_INVALIDA` | El producto no está en venta |
| 601 | - | Falta el token o no es válido |

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/680/retiro
```

### `POST /api/v1/productos/{id}/reingreso`

- **Auth:** `[Authorize]`
- **Resumen:** vuelve a poner en venta un producto retirado.
- **Necesidad:** volver a vender un producto que se había retirado.

**Request:** `id` en la ruta, sin cuerpo.

**Respuesta:** `Response<CicloVidaResponseDto>` con `estado: "EN_VENTA"`, `inicioVenta` con la fecha actual,
`finVenta: null` y `message: "Producto de nuevo en venta."`.

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 409 | `TRANSICION_INVALIDA` | El producto no está fuera de venta (ya está en venta o está descontinuado) |
| 601 | - | Falta el token o no es válido |

```json
{
  "success": false,
  "message": "Un producto en estado EN_VENTA no puede pasar a EN_VENTA.",
  "correlationId": "…",
  "timestamp": "…",
  "errors": { "_code": ["TRANSICION_INVALIDA"] }
}
```

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/680/reingreso
```

### `POST /api/v1/productos/{id}/descontinuacion`

- **Auth:** `[Authorize]`
- **Resumen:** descontinúa definitivamente un producto que ya está fuera de venta.
- **Necesidad:** cerrar para siempre un producto. No tiene vuelta atrás.

**Request:** `id` en la ruta, sin cuerpo.

**Respuesta:** `Response<CicloVidaResponseDto>` con `estado: "DESCONTINUADO"`, `fechaDescontinuacion` con la fecha
actual, `transicionesPermitidas: []` y `message: "Producto descontinuado."`.

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 409 | `PRODUCTO_EN_VENTA` | El producto sigue en venta: primero hay que retirarlo |
| 409 | `TRANSICION_INVALIDA` | El producto ya está descontinuado |
| 601 | - | Falta el token o no es válido |

```bash
curl -X POST -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/680/descontinuacion
```

### `GET /api/v1/catalogo/ciclo-vida`

- **Auth:** `[Authorize]`
- **Resumen:** cuenta los productos que hay en cada estado.
- **Necesidad:** ver de un vistazo cómo está repartido el catálogo.

**Request:** sin parámetros.

**Respuesta:** `Response<IReadOnlyList<CicloVidaResumenResponseDto>>`. Solo aparecen los estados que tienen productos.

```json
{
  "success": true,
  "result": [
    { "estado": "EN_VENTA", "total": 406, "terminados": 197, "componentes": 209 },
    { "estado": "FUERA_DE_VENTA", "total": 98, "terminados": 98, "componentes": 0 }
  ],
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

| Campo | Significado |
|---|---|
| `terminados` | Productos que se venden (`FinishedGoodsFlag = 1`) |
| `componentes` | Piezas para fabricar (`FinishedGoodsFlag = 0`) |

**Errores:** solo los comunes (601 sin token o token inválido).

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/catalogo/ciclo-vida
```
