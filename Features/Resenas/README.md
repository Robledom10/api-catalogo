# Reseñas

Los clientes califican productos de 1 a 5 estrellas, y se puede consultar el promedio y cuántas reseñas hay de cada
estrella. Solo se reseñan productos en venta, y cada email reseña un producto una sola vez. Todo se guarda en
`Production.ProductReview`.

Es parte del [requerimiento del catálogo internacional](../../docs/project/requirements/catalogo-internacional.md).

## Endpoints

Detalle en [docs/api/Resenas.md](../../docs/api/Resenas.md).

- `POST /api/v1/productos/{id}/resenas`: crea una reseña.
- `GET /api/v1/productos/{id}/resenas`: reseñas del producto, de la más nueva a la más vieja.
- `GET /api/v1/productos/{id}/resenas/resumen`: total, promedio y cuántas hay de cada estrella.
- `GET /api/v1/resenas/mejor-valorados?top=&minimo=`: ranking de productos por promedio.

```bash
TOKEN=$(bash scripts/token.sh)
curl -X POST http://localhost:8080/api/v1/productos/937/resenas \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "nombre": "Ana", "email": "ana@correo.com", "calificacion": 5, "comentario": "Muy buena" }'
```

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

## Errores

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | Falta `nombre` o `email`, email inválido, `calificacion` fuera de 1 a 5, `top` o `minimo` fuera de rango |
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 409 | `RESENA_DUPLICADA` | Ese email ya reseñó ese producto |
| 422 | `PRODUCTO_NO_EN_VENTA` | El producto está fuera de venta o descontinuado |

## Cómo funciona

Para crear una reseña, dentro de una transacción:

1. Se lee el producto con `UPDLOCK, HOLDLOCK`. Si no existe, 404.
2. Si no está en venta, 422. El estado se calcula con `EstadosProducto.Desde`, la misma regla de CicloVida.
3. Si ese email ya reseñó el producto, 409. El email se guarda sin espacios y en minúsculas, así `" Ana@Correo.com "`
   y `ana@correo.com` cuentan como el mismo.
4. Se hace el `INSERT` con `OUTPUT INSERTED`, que devuelve la fila creada con su id y su fecha.

El bloqueo del paso 1 es para los duplicados: si llegan dos reseñas iguales al mismo tiempo, la segunda espera a que la
primera termine y luego ve que ya existe. Lo probé con dos POST a la vez: uno dio 200 y el otro 409.

El email no se devuelve en ninguna respuesta porque es un dato personal.

En el resumen, el SQL solo trae las estrellas que tienen reseñas, así que el servicio completa las que faltan con 0
para que siempre salgan las 5. El promedio se calcula en decimal: con enteros, 7 / 2 daría 3 y no 3.5. En el ranking,
`HAVING COUNT(1) >= @minimo` deja solo los productos con al menos ese número de reseñas.
