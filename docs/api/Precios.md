# API de Precios

Permite consultar el precio de un producto en cualquier fecha y moneda, revisar que cumpla el margen mínimo, y
cambiarlo sin que los periodos se crucen ni el cambio se aplique dos veces.

Implementación y patrones de diseño: [Features/Precios/README.md](../../Features/Precios/README.md).

Los errores traen el código en `errors._code`:

```json
{
  "success": false,
  "message": "El precio 10 está por debajo del mínimo permitido (15.05): costo más 15 %.",
  "correlationId": "…",
  "timestamp": "…",
  "errors": { "_code": ["PRECIO_BAJO_MARGEN"] }
}
```

En un 400, además de `_code: ["DATOS_INVALIDOS"]`, viene un campo por cada dato con error:

```json
{
  "success": false,
  "message": "La petición tiene datos inválidos.",
  "correlationId": "…",
  "timestamp": "…",
  "errors": { "_code": ["DATOS_INVALIDOS"], "Idempotency-Key": ["El header Idempotency-Key es obligatorio."] }
}
```

Todos los endpoints pueden responder además 601 (falta el token o no es válido) y 404 `PRODUCTO_NO_ENCONTRADO` cuando
llevan `{id}`.

## Endpoints

### `GET /api/v1/productos/{id}/precios`

- **Auth:** `[Authorize]`
- **Resumen:** muestra el precio actual de un producto y todos sus periodos de precio.
- **Necesidad:** ver cómo ha cambiado el precio y cuál está vigente.

**Request:** `id` (ruta, int).

**Respuesta:** `Response<HistorialPreciosResponseDto>`. Los periodos van del más nuevo al más viejo; `hasta: null`
es el vigente.

```json
{
  "success": true,
  "result": {
    "productoId": 707,
    "nombre": "Sport-100 Helmet, Red",
    "precioActual": 34.99,
    "periodos": [
      { "desde": "2013-05-30T00:00:00", "hasta": null, "precio": 34.99 },
      { "desde": "2012-05-30T00:00:00", "hasta": "2013-05-29T00:00:00", "precio": 33.6442 },
      { "desde": "2011-05-31T00:00:00", "hasta": "2012-05-29T00:00:00", "precio": 33.6442 }
    ]
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/707/precios
```

### `POST /api/v1/productos/{id}/precios`

- **Auth:** `[Authorize]`
- **Resumen:** cambia el precio: cierra el periodo vigente y abre uno nuevo. Repetir con la misma `Idempotency-Key` no lo cambia dos veces.
- **Necesidad:** actualizar el precio de venta respetando el margen y el historial, aunque el cliente reintente.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `id` | ruta | int | Sí | |
| `Idempotency-Key` | header | string(≤100) | Sí | Un valor nuevo por cada cambio distinto. Reusarlo con los mismos datos devuelve la respuesta guardada (24 h) |
| `precio` | cuerpo | decimal | Sí | Entre 0.01 y 100000000, en USD |
| `desde` | cuerpo | date | No | Día en que empieza. Sin él, hoy. No puede ser futuro ni ≤ al último día con precio |

```json
{ "precio": 40, "desde": "2026-12-26" }
```

**Respuesta:** `Response<CambioPrecioResponseDto>`, con `message: "Precio cambiado."`.

```json
{
  "success": true,
  "result": {
    "productoId": 707,
    "nombre": "Sport-100 Helmet, Red",
    "precioAnterior": 34.99,
    "precioNuevo": 40.0,
    "desde": "2026-12-26T00:00:00",
    "periodoAnteriorHasta": "2026-12-25T00:00:00",
    "costo": 13.0863,
    "precioMinimo": 15.05,
    "esSimulacion": false,
    "repetida": false
  },
  "message": "Precio cambiado.",
  "correlationId": "…",
  "timestamp": "…"
}
```

| Campo | Significado |
|---|---|
| `periodoAnteriorHasta` | Último día del periodo que se cerró; `null` si no había periodo vigente |
| `costo` / `precioMinimo` | Costo vigente en `desde` y el mínimo permitido (costo + 15 %, redondeado hacia arriba) |
| `repetida` | `true` si es la respuesta guardada de un intento anterior con la misma clave. También llega el header `Idempotency-Replayed: true` |

**Errores** (las reglas se revisan en este orden y se responde la primera que falle)

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | Falta `Idempotency-Key`, o `precio`/`desde` fuera de rango |
| 422 | `PRODUCTO_SIN_PRECIO` | Es un componente |
| 422 | `PRODUCTO_DESCONTINUADO` | Está descontinuado |
| 422 | `FECHA_VIGENCIA_FUTURA` | `desde` es posterior a hoy |
| 422 | `FECHA_ANTERIOR_A_VIGENCIA` | `desde` no es posterior al último día con precio (incluye un segundo cambio el mismo día) |
| 422 | `PRECIO_BAJO_MARGEN` | El precio es menor que el costo + 15 % |
| 422 | `PRECIO_SIN_CAMBIO` | El precio es igual al actual |
| 409 | `OPERACION_EN_PROCESO` | La misma clave se está procesando en otra petición |
| 422 | `CLAVE_IDEMPOTENCIA_REUTILIZADA` | La clave ya se usó con otro producto, precio o fecha |

```bash
curl -X POST http://localhost:8080/api/v1/productos/707/precios \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -H "Idempotency-Key: cambio-707-001" -d '{ "precio": 40 }'
```

### `POST /api/v1/productos/{id}/precios/simulacion`

- **Auth:** `[Authorize]`
- **Resumen:** revisa las reglas de un cambio de precio y muestra qué pasaría, sin guardar nada.
- **Necesidad:** saber antes de cambiar si el precio es válido y cuál es el mínimo permitido.

**Request:** `id` (ruta) y el mismo cuerpo que el cambio. No lleva `Idempotency-Key`.

**Respuesta:** igual que el cambio, con `esSimulacion: true` y `message: "Simulación: no se guardó nada."`.

**Errores:** los de las reglas del cambio (400 y los 422 de `PRODUCTO_SIN_PRECIO` a `PRECIO_SIN_CAMBIO`).

```bash
curl -X POST http://localhost:8080/api/v1/productos/707/precios/simulacion \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{ "precio": 10 }'
```

### `GET /api/v1/productos/{id}/precios/conversion`

- **Auth:** `[Authorize]`
- **Resumen:** convierte el precio de un producto a otra moneda, con el precio y la tasa de la fecha.
- **Necesidad:** cotizar a un cliente en su moneda, incluso en una fecha pasada.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `id` | ruta | int | Sí | |
| `moneda` | query | string(3) | Sí | Código ISO; no distingue mayúsculas |
| `fecha` | query | date | No | Con ella se usan el precio y la tasa de ese día (o la tasa anterior más reciente). Sin ella, el precio actual y la última tasa |

**Respuesta:** `Response<ConversionPrecioResponseDto>`

```json
{
  "success": true,
  "result": {
    "productoId": 707,
    "nombre": "Sport-100 Helmet, Red",
    "fecha": "2013-07-15T00:00:00",
    "precioUsd": 34.99,
    "moneda": "EUR",
    "tasa": 1.1291,
    "fechaTasa": "2013-07-15T00:00:00",
    "esTasaAnterior": false,
    "precioConvertido": 39.51
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | Falta `moneda`, no tiene 3 letras, o `fecha` inválida |
| 404 | `MONEDA_NO_ENCONTRADA` | La moneda no existe |
| 422 | `PRODUCTO_SIN_PRECIO` | Es un componente |
| 422 | `PRECIO_NO_DISPONIBLE` | Ese día el producto no tenía precio |
| 422 | `TASA_NO_DISPONIBLE` | La moneda no tiene tasa ese día ni antes |

```bash
curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/v1/productos/707/precios/conversion?moneda=EUR&fecha=2013-07-15"
```

### `GET /api/v1/productos/{id}/precios/margen`

- **Auth:** `[Authorize]`
- **Resumen:** compara el precio actual con el costo y dice si cumple el margen mínimo del 15 %.
- **Necesidad:** revisar la rentabilidad de un producto.

**Request:** `id` (ruta).

**Respuesta:** `Response<MargenResponseDto>`

```json
{
  "success": true,
  "result": {
    "productoId": 707,
    "nombre": "Sport-100 Helmet, Red",
    "precio": 34.99,
    "costo": 13.0863,
    "precioMinimo": 15.05,
    "margenPorcentaje": 167.38,
    "cumpleMargen": true
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

**Errores:** 422 `PRODUCTO_SIN_PRECIO` si es un componente.

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/707/precios/margen
```

### `GET /api/v1/precios/alertas-margen`

- **Auth:** `[Authorize]`
- **Resumen:** lista los productos en venta cuyo precio no alcanza el costo más el porcentaje (15 % si no se manda).
- **Necesidad:** encontrar los productos que hay que subir de precio.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `porcentaje` | query | decimal | No | Entre 0 y 1000. Por defecto 15 |

**Respuesta:** `Response<List<MargenResponseDto>>`, con la misma forma del endpoint de margen. Con el 15 % la base de
desarrollo no tiene ningún producto en alerta (`[]`); con `porcentaje=100` aparecen 129.

**Errores:** 400 `DATOS_INVALIDOS` si `porcentaje` está fuera de rango.

```bash
curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/v1/precios/alertas-margen?porcentaje=100"
```
