# Documentación de la API

Un archivo por controller, con lo que necesita quien consume la API: ruta, parámetros, respuesta y errores.

- [CicloVida.md](CicloVida.md)
- [Monedas.md](Monedas.md)
- [Precios.md](Precios.md)
- [Resenas.md](Resenas.md)
- [Catalogo.md](Catalogo.md)

Para qué sirve la API y sus casos de uso: [requerimiento del catálogo](../project/requirements/catalogo-internacional.md).

Todas las rutas empiezan por `/api/v1` y piden un token JWT (`[Authorize]`). Sin token, o con un `Origin` no permitido,
la respuesta es 601. Las respuestas usan el formato de Optiplant: `success`, `result`, `message`, `correlationId` y
`timestamp`. En los errores, el código va en `errors._code`.

## `servedBy`: qué réplica respondió

Todas las respuestas de `/api/...`, también las de error, dicen qué réplica las atendió. Lo agrega
[ServidoPorMiddleware](../../Shared/Middleware/ServidoPorMiddleware.cs). `/health` y `/swagger` no lo llevan.

- Headers `X-Served-By-IP` (por ejemplo `10.0.1.5`) y `X-Served-By-Host` (por ejemplo `api-2`).
- Campo `servedBy` al final del JSON:

```json
{
  "success": true,
  "result": { "…": "…" },
  "message": "Operación exitosa",
  "correlationId": "…",
  "timestamp": "…",
  "servedBy": { "ip": "10.0.1.5", "host": "api-2" }
}
```

`host` es el `hostname` del contenedor (`api-1`, `api-2`…) e `ip` es su IP en la red de Swarm. Los ejemplos de los
demás archivos no repiten `servedBy`, pero todas las respuestas lo traen.

El middleware va en `Program.cs` antes de `ReglaNegocioMiddleware`, para que las respuestas de error (404, 409, 422)
también lo lleven.
