# Precios

Consulta y cambia los precios. Un precio vale durante un periodo (desde, hasta) en
`Production.ProductListPriceHistory`. Cambiarlo cierra el periodo vigente y abre uno nuevo, sin que dos periodos se
crucen.

Es parte del [requerimiento del catálogo internacional](../../docs/project/requirements/catalogo-internacional.md).

## Endpoints

Detalle en [docs/api/Precios.md](../../docs/api/Precios.md).

- `GET /api/v1/productos/{id}/precios`: precio actual y todos los periodos.
- `POST /api/v1/productos/{id}/precios`: cambia el precio. Exige el header `Idempotency-Key`.
- `POST /api/v1/productos/{id}/precios/simulacion`: revisa las mismas reglas y dice qué pasaría, sin guardar.
- `GET /api/v1/productos/{id}/precios/conversion?moneda=&fecha=`: el precio en otra moneda.
- `GET /api/v1/productos/{id}/precios/margen`: compara el precio con el costo + 15 %.
- `GET /api/v1/precios/alertas-margen?porcentaje=`: productos en venta que no cumplen el margen.

```bash
TOKEN=$(bash scripts/token.sh)
curl -X POST http://localhost:8080/api/v1/productos/707/precios \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -H "Idempotency-Key: cambio-707-001" \
  -d '{ "precio": 40 }'
```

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

## Errores

| HTTP | Código | Cuándo |
|---|---|---|
| 400 | `DATOS_INVALIDOS` | Falta `Idempotency-Key` o `moneda`, `precio` fuera de rango, fecha inválida |
| 404 | `PRODUCTO_NO_ENCONTRADO` | El producto no existe |
| 404 | `MONEDA_NO_ENCONTRADA` | La moneda de la conversión no existe |
| 409 | `OPERACION_EN_PROCESO` | Otra petición con la misma `Idempotency-Key` se está procesando |
| 422 | `PRODUCTO_SIN_PRECIO` | Es un componente: solo los productos terminados tienen precio |
| 422 | `PRODUCTO_DESCONTINUADO` | El producto está descontinuado |
| 422 | `FECHA_VIGENCIA_FUTURA` | `desde` es posterior a hoy |
| 422 | `FECHA_ANTERIOR_A_VIGENCIA` | `desde` no es posterior al último día que ya tiene precio |
| 422 | `PRECIO_BAJO_MARGEN` | El precio es menor que el costo vigente en `desde` + 15 % |
| 422 | `PRECIO_SIN_CAMBIO` | El precio es igual al actual |
| 422 | `PRECIO_NO_DISPONIBLE` | Conversión con fecha: ese día el producto no tenía precio |
| 422 | `TASA_NO_DISPONIBLE` | Conversión: la moneda no tiene tasa ese día ni antes |
| 422 | `CLAVE_IDEMPOTENCIA_REUTILIZADA` | La `Idempotency-Key` ya se usó con otro producto, precio o fecha |

## Cómo se cambia un precio

Ejemplo con el producto 707 y `desde = 2026-12-26`, todo en una transacción:

1. Se cierra el periodo vigente: `EndDate = 2026-12-25`.
2. Se abre el nuevo: `StartDate = 2026-12-26`, sin `EndDate`.
3. Se actualiza `Product.ListPrice`.

Como las fechas son días, cada producto admite un solo cambio por día. El producto se lee con `UPDLOCK, HOLDLOCK`, así
que si llegan dos cambios a la vez el segundo espera y luego responde `FECHA_ANTERIOR_A_VIGENCIA`.

## Las 6 reglas (patrón Chain of Responsibility)

Antes de guardar se revisan 6 reglas, en este orden: producto terminado, no descontinuado, fecha no futura, fecha
posterior al último periodo, margen mínimo y precio distinto al actual. Cada regla es una clase en `Handlers/` que
hereda de `ValidacionPrecio`. Si la regla se cumple le pasa el turno a la siguiente; si no, lanza su excepción y la
cadena se corta. `CambioPrecioService.CrearCadenaDeValidaciones` arma la cadena, y agregar una regla es crear su clase
y engancharla ahí.

La simulación usa la misma cadena, así que si la simulación pasa, el cambio real también.

El margen se calcula con el costo vigente en `desde` (de `ProductCostHistory`, o de `Product.StandardCost` si no hay
historial), y el precio mínimo se redondea hacia arriba al centavo para no aceptar un precio apenas por debajo del 15 %.

## Idempotencia (patrón Decorator)

Si el cliente manda un cambio y se corta la red, no sabe si se guardó y lo reintenta. Con varias réplicas, cada intento
puede caer en una distinta. Para que el precio no cambie dos veces, el cliente manda un `Idempotency-Key` único por
cambio.

`CambioPrecioIdempotente` envuelve al servicio real (`CambioPrecioService`) e implementa la misma interfaz. Antes de
llamarlo reserva la clave en Redis, que comparten todas las réplicas, con `SET NX` ("guardar solo si no existe"). Como
Redis ejecuta un comando a la vez, si dos réplicas reservan la misma clave al mismo tiempo solo una lo logra. El
servicio real no sabe nada de Redis, y el controller no sabe que habla con un decorador.

```mermaid
sequenceDiagram
    participant Cliente
    participant Decorador as CambioPrecioIdempotente
    participant Redis
    participant Real as CambioPrecioService
    Cliente->>Decorador: POST precios (Idempotency-Key: k1)
    Decorador->>Redis: SET NX k1 = EN_PROCESO (30 s)
    alt primer intento
        Redis-->>Decorador: true
        Decorador->>Real: CambiarPrecio
        Real-->>Decorador: respuesta
        Decorador->>Redis: SET k1 = TERMINADO + respuesta (24 h)
        Decorador-->>Cliente: 200
    else repetición
        Redis-->>Decorador: false
        Decorador->>Redis: GET k1
        Decorador-->>Cliente: 200 con la respuesta guardada
    end
```

- Misma clave y mismos datos, ya terminada: devuelve la respuesta guardada con `repetida: true` y el header
  `Idempotency-Replayed: true`, sin cambiar nada.
- Misma clave, todavía en proceso: 409 `OPERACION_EN_PROCESO`.
- Misma clave con otros datos: 422 `CLAVE_IDEMPOTENCIA_REUTILIZADA`.
- Si el primer intento falló por una regla, la clave se libera para reintentar con los datos corregidos.
- Si la API se cae a mitad del cambio, la reserva vence a los 30 segundos.

## Configuración

`appsettings.json` tiene la sección `Redis`; en Docker se cambia con `Redis__Connection`. Para probar en local:

```bash
docker run -d --name catalogo-redis -p 6379:6379 public.ecr.aws/docker/library/redis:alpine
```

`Idempotency-Key` está en `Origin:Headers` porque en Production solo pasan los headers de esa lista.
