# API de Reseñas

Permite que los clientes califiquen los productos en venta y que el catálogo muestre cuán bien valorado está cada
uno: promedio, distribución por estrellas y ranking.

Implementación y decisiones: [Features/Resenas/README.md](../../Features/Resenas/README.md).

Los errores traen el código en `errors._code`:

```json
{
  "success": false,
  "message": "Ese email ya tiene una reseña del producto 937.",
  "correlationId": "…",
  "timestamp": "…",
  "errors": { "_code": ["RESENA_DUPLICADA"] }
}
```

Todos los endpoints pueden responder además 601 (falta el token o no es válido) y 404 `PRODUCTO_NO_ENCONTRADO` cuando
llevan `{id}`.

## Endpoints

### `POST /api/v1/productos/{id}/resenas`

- **Auth:** `[Authorize]`
- **Resumen:** crea una reseña de 1 a 5 estrellas. Solo productos en venta y una por email.
- **Necesidad:** que un cliente deje su opinión sobre un producto.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `id` | ruta | int | Sí | |
| `nombre` | cuerpo | string(≤50) | Sí | |
| `email` | cuerpo | string(≤50) | Sí | Debe ser un email válido. Se guarda sin espacios y en minúsculas. No se devuelve en ninguna respuesta |
| `calificacion` | cuerpo | int | Sí | De 1 a 5 |
| `comentario` | cuerpo | string(≤3850) | No | |

```json
{ "nombre": "Ana", "email": "ana@correo.com", "calificacion": 5, "comentario": "Muy buena" }
```

**Respuesta:** `Response<ResenaResponseDto>`, con `message: "Reseña creada."`.

```json
{
  "success": true,
  "result": {
    "id": 5,
    "productoId": 937,
    "nombre": "Ana",
    "calificacion": 5,
    "comentario": "Muy buena",
    "fecha": "2026-12-27T14:20:53.963"
  },
  "message": "Reseña creada.",
  "correlationId": "…",
  "timestamp": "…"
}
```

**Errores**

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | Falta `nombre` o `email`, email inválido, `calificacion` fuera de 1–5. Detalle en `errors.Nombre`, `errors.Email`, `errors.Calificacion` |
| 409 | `RESENA_DUPLICADA` | Ese email ya reseñó el producto. No importan mayúsculas ni espacios |
| 422 | `PRODUCTO_NO_EN_VENTA` | El producto está `FUERA_DE_VENTA` o `DESCONTINUADO` |

```bash
curl -X POST http://localhost:8080/api/v1/productos/937/resenas \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "nombre": "Ana", "email": "ana@correo.com", "calificacion": 5 }'
```

### `GET /api/v1/productos/{id}/resenas`

- **Auth:** `[Authorize]`
- **Resumen:** lista las reseñas de un producto, de la más nueva a la más vieja.
- **Necesidad:** mostrar las opiniones en la página del producto.

**Request:** `id` (ruta, int).

**Respuesta:** `Response<List<ResenaResponseDto>>`. Lista vacía si el producto existe pero no tiene reseñas.

```json
{
  "success": true,
  "result": [
    { "id": 3, "productoId": 937, "nombre": "Jill", "calificacion": 2, "comentario": "Maybe it's just because…", "fecha": "2013-11-15T00:00:00" },
    { "id": 2, "productoId": 937, "nombre": "David", "calificacion": 4, "comentario": "A little on the heavy side…", "fecha": "2013-11-15T00:00:00" }
  ],
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/937/resenas
```

### `GET /api/v1/productos/{id}/resenas/resumen`

- **Auth:** `[Authorize]`
- **Resumen:** da el total, el promedio de estrellas y cuántas reseñas hay de cada calificación.
- **Necesidad:** mostrar "3.0 ★ (2 reseñas)" y las barras de distribución.

**Request:** `id` (ruta, int).

**Respuesta:** `Response<ResumenResenasResponseDto>`. `distribucion` siempre trae 5 elementos, de 5 a 1 estrellas;
sin reseñas, `total` y `promedio` son 0.

```json
{
  "success": true,
  "result": {
    "productoId": 937,
    "nombre": "HL Mountain Pedal",
    "total": 2,
    "promedio": 3.0,
    "distribucion": [
      { "estrellas": 5, "cantidad": 0, "porcentaje": 0.0 },
      { "estrellas": 4, "cantidad": 1, "porcentaje": 50.0 },
      { "estrellas": 3, "cantidad": 0, "porcentaje": 0.0 },
      { "estrellas": 2, "cantidad": 1, "porcentaje": 50.0 },
      { "estrellas": 1, "cantidad": 0, "porcentaje": 0.0 }
    ]
  },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

```bash
curl -H "Authorization: Bearer $TOKEN" http://localhost:8080/api/v1/productos/937/resenas/resumen
```

### `GET /api/v1/resenas/mejor-valorados`

- **Auth:** `[Authorize]`
- **Resumen:** lista los productos con mejor promedio que tienen al menos un mínimo de reseñas.
- **Necesidad:** destacar los productos mejor valorados.

**Request**

| Parámetro | En | Tipo | Obligatorio | Notas |
|---|---|---|:---:|---|
| `top` | query | int | No | Entre 1 y 100. Por defecto 10 |
| `minimo` | query | int | No | Mínimo de reseñas para entrar al ranking. Entre 1 y 1000. Por defecto 1 |

**Respuesta:** `Response<List<ProductoValoradoDto>>`, ordenada por promedio y luego por cantidad de reseñas.

```json
{
  "success": true,
  "result": [
    { "productoId": 709, "nombre": "Mountain Bike Socks, M", "promedio": 5.0, "total": 1 },
    { "productoId": 798, "nombre": "Road-550-W Yellow, 40", "promedio": 5.0, "total": 1 },
    { "productoId": 937, "nombre": "HL Mountain Pedal", "promedio": 3.0, "total": 2 }
  ],
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…"
}
```

**Errores:** 400 `DATOS_INVALIDOS` si `top` o `minimo` están fuera de rango.

```bash
curl -H "Authorization: Bearer $TOKEN" "http://localhost:8080/api/v1/resenas/mejor-valorados?top=5&minimo=2"
```
