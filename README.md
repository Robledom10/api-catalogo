# Catálogo internacional (semillero_catalogo_api)

API en .NET 10 sobre AdventureWorks, hecha con Optiplant.Core. Maneja el catálogo de productos: su ciclo de vida, los
precios y el margen, varias monedas e idiomas, reseñas y el árbol de categorías. Corre en Docker Swarm con varias
réplicas, y cada respuesta dice qué réplica la atendió (`servedBy`).

No agregué tablas ni columnas: todo sale de las tablas que ya trae AdventureWorks.

Más detalle de cómo está construido por dentro: [docs/OVERVIEW.md](docs/OVERVIEW.md). El alcance y los casos de
uso están en [docs/project/](docs/project/README.md), y las tablas y transacciones en [docs/db/](docs/db/README.md).

## Arquitectura

```mermaid
flowchart LR
    cliente["Postman"] -->|"JWT + Origin"| ingress{{"Balanceador de Swarm :8080"}}
    ingress --> api["api-1 ... api-5"]
    api --> redis[("Redis")]
    api -->|"host.docker.internal:1433"| sql[("SQL Server<br/>AdventureWorks")]
```

La API no guarda estado, así que cualquier réplica atiende cualquier petición. Redis lo comparten todas las réplicas
para la idempotencia del cambio de precio. SQL Server queda fuera del stack
([por qué](docs/decisions/2026-12-27_base-de-datos-fuera-del-stack.md)).

## Reglas de negocio

1. **Ciclo de vida**: `EN_VENTA` → `FUERA_DE_VENTA` → `DESCONTINUADO`. El estado se calcula con `SellEndDate` y
   `DiscontinuedDate`.
2. **Periodos de precio sin solapes**: un precio nuevo cierra el periodo vigente.
3. **Margen mínimo**: el precio debe ser al menos el costo + 15 %.
4. **Multimoneda**: conversión con la tasa del día o la última anterior.
5. **Multilenguaje**: si no hay descripción en el idioma pedido, se entrega en inglés y se avisa.
6. **Reseñas**: solo de productos en venta, una por email y producto.
7. **Árbol del catálogo**: categoría → subcategoría → modelo → producto, con conteo de productos en venta y precio
   mínimo y máximo.
8. **Cambio de precio idempotente**: con el header `Idempotency-Key`, repetir la petición no cambia el precio dos veces,
   aunque caiga en otra réplica.

## Ciclo de vida del producto

```mermaid
stateDiagram-v2
    [*] --> EN_VENTA
    EN_VENTA --> FUERA_DE_VENTA : retiro
    FUERA_DE_VENTA --> EN_VENTA : reingreso
    FUERA_DE_VENTA --> DESCONTINUADO : descontinuacion
    DESCONTINUADO --> [*]
```

El estado no se guarda en una columna, se deduce de las fechas del producto. No se puede descontinuar uno que sigue en
venta, y uno descontinuado no vuelve a venderse. Más detalle en [CicloVida](Features/CicloVida/README.md).

## Endpoints

Todos empiezan por `/api/v1` y piden token JWT. El detalle de cada uno está en [docs/api/](docs/api/).

| # | Feature | Endpoint | Qué resuelve |
|---|---|---|---|
| 1 | [CicloVida](docs/api/CicloVida.md) | `GET productos/{id}/ciclo-vida` | Saber si un producto se puede vender, retirar o descontinuar |
| 2 | [CicloVida](docs/api/CicloVida.md) | `POST productos/{id}/retiro` | Dejar de vender un producto sin perderlo |
| 3 | [CicloVida](docs/api/CicloVida.md) | `POST productos/{id}/reingreso` | Volver a vender un producto retirado |
| 4 | [CicloVida](docs/api/CicloVida.md) | `POST productos/{id}/descontinuacion` | Cerrar un producto para siempre |
| 5 | [CicloVida](docs/api/CicloVida.md) | `GET catalogo/ciclo-vida` | Ver cuántos productos hay en cada estado |
| 6 | [Monedas](docs/api/Monedas.md) | `GET monedas` | Saber en qué monedas se puede cotizar |
| 7 | [Monedas](docs/api/Monedas.md) | `GET monedas/{codigo}/tasa?fecha=` | Conocer la tasa de una fecha, o la anterior más reciente |
| 8 | [Precios](docs/api/Precios.md) | `GET productos/{id}/precios` | Ver el precio vigente y cómo ha cambiado |
| 9 | [Precios](docs/api/Precios.md) | `POST productos/{id}/precios` | Cambiar el precio sin perder la historia ni duplicar el cambio |
| 10 | [Precios](docs/api/Precios.md) | `POST productos/{id}/precios/simulacion` | Saber si un precio es válido antes de cambiarlo |
| 11 | [Precios](docs/api/Precios.md) | `GET productos/{id}/precios/conversion?moneda=&fecha=` | Cotizar a un cliente en su moneda |
| 12 | [Precios](docs/api/Precios.md) | `GET productos/{id}/precios/margen` | Revisar cuánto se gana con un producto |
| 13 | [Precios](docs/api/Precios.md) | `GET precios/alertas-margen?porcentaje=` | Encontrar los productos que se venden por debajo del margen |
| 14 | [Reseñas](docs/api/Resenas.md) | `POST productos/{id}/resenas` | Que un cliente opine sobre un producto |
| 15 | [Reseñas](docs/api/Resenas.md) | `GET productos/{id}/resenas` | Mostrar las opiniones de un producto |
| 16 | [Reseñas](docs/api/Resenas.md) | `GET productos/{id}/resenas/resumen` | Mostrar el promedio y cuántas reseñas hay de cada calificación |
| 17 | [Reseñas](docs/api/Resenas.md) | `GET resenas/mejor-valorados?top=&minimo=` | Destacar los productos mejor calificados |
| 18 | [Catálogo](docs/api/Catalogo.md) | `GET catalogo/arbol` | Navegar todo el catálogo con conteos y rangos de precio |
| 19 | [Catálogo](docs/api/Catalogo.md) | `GET catalogo/categorias/{id}` | Cargar solo la categoría que el cliente abrió |
| 20 | [Catálogo](docs/api/Catalogo.md) | `GET catalogo/productos/{id}?idioma=` | Mostrar la ficha de un producto en el idioma del cliente |
| 21 | [Catálogo](docs/api/Catalogo.md) | `GET catalogo/idiomas` | Saber qué tan traducido está el catálogo en cada idioma |

En total son 21. Además están `/health/live` y `/health/ready`, sin token, para el healthcheck de Swarm.

Errores: 400 datos inválidos, 404 no existe, 409 conflicto de estado o reseña repetida, 422 regla de negocio rota y 601
sin token u `Origin` no permitido (código de Optiplant).

## Patrones de diseño

- **State** (CicloVida): cada estado del producto es una clase y decide qué transiciones permite.
- **Strategy** (Monedas): una estrategia para el dólar (tasa 1) y otra que busca la tasa en `Sales.CurrencyRate`.
- **Chain of Responsibility** (Precios): las 6 validaciones del cambio de precio van en cadena; la primera que falla
  corta.
- **Decorator** (Precios): `CambioPrecioIdempotente` envuelve al servicio real y le agrega la idempotencia con Redis sin
  modificarlo.
- **Composite** (Catálogo): categorías y modelos se tratan igual; los totales se calculan recorriendo el árbol.

## Antes de empezar: crear la clave JWT

El repositorio no trae claves. Crea una y usa la misma en todos los pasos de este README:

```bash
export JWT_SECRET_KEY="$(openssl rand -base64 48)"
echo "$JWT_SECRET_KEY"
```

- **Local:** en `Properties/launchSettings.json`.
- **Docker Swarm:** en el secret `catalogo_jwt`.
- **Postman:** en la variable `jwtSecret` de la colección.
- **curl:** `TOKEN=$(bash scripts/token.sh)` la toma de la variable que acabas de exportar.

Si la clave no es la misma, la API responde 601.

## Correrlo en local

Necesitas .NET 10, SQL Server con AdventureWorks y, para el cambio de precio, Redis:

```bash
docker run -d --name catalogo-redis -p 6379:6379 public.ecr.aws/docker/library/redis:alpine
```

La contraseña de la base y el JWT no están en `appsettings.json`. En local van en `Properties/launchSettings.json`,
que no se sube al repositorio (está en `.gitignore`):

```json
{
  "profiles": {
    "semillero_catalogo_api": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:8080",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "JWT_SECRET_KEY": "<la clave que creaste>",
        "Database__Default__ConnectionString": "Server=localhost,1433;Database=AdventureWorks2019;User Id=sa;Password=<contraseña>;TrustServerCertificate=True"
      }
    }
  }
}
```

Después `dotnet run`. Swagger queda en http://localhost:8080/swagger (solo en Development).

## Desplegar en Docker Swarm

Archivos: [Dockerfile](Dockerfile), [docker-stack.yml](docker-stack.yml) y
[scripts/docker-entrypoint.sh](scripts/docker-entrypoint.sh), que pasa los secrets de Swarm a variables de entorno.

```bash
docker swarm init

# Imagen. El PAT de NuGet va como secret de BuildKit y no queda en la imagen.
read -rs -p "PAT de NuGet: " OPC_NUGET_PAT; export OPC_NUGET_PAT
DOCKER_BUILDKIT=1 docker build --secret id=nuget_pat,env=OPC_NUGET_PAT -t semillero-catalogo-api:1.1 .
unset OPC_NUGET_PAT

# Secrets: así ninguna contraseña queda escrita en el YAML.
printf '%s' "$JWT_SECRET_KEY" | docker secret create catalogo_jwt -
read -rs -p "Contraseña de sa: " PW
printf 'Server=host.docker.internal,1433;Database=AdventureWorks2019;User Id=sa;Password=%s;TrustServerCertificate=True' "$PW" | docker secret create catalogo_db -
unset PW

# Despliegue y escalado
docker stack deploy -c docker-stack.yml semillero
docker service scale semillero_api=5
```

Para ver las réplicas: `docker service ps semillero_api`. Para quitar el stack: `docker stack rm semillero`.

El stack tiene 3 réplicas, `restart_policy` para recrear las que se caen, `update_config` para actualizar de a una sin
cortar el servicio, red overlay, healthcheck a `/health/live` y los secrets `catalogo_jwt` y `catalogo_db`.

En Production, Optiplant rechaza las peticiones sin un header `Origin` permitido. Por eso el stack permite `http` y
`localhost`, y la colección de Postman manda `Origin: http://localhost`.

## Pruebas con Postman

Importa [Postman/Semillero.postman_collection.json](Postman/Semillero.postman_collection.json) y configura las variables
de la colección: `baseUrl` = `http://localhost:8080/api/v1` y `jwtSecret` = el mismo valor de `JWT_SECRET_KEY`.

La colección arma el token antes de cada petición. Después de cada respuesta revisa los headers `X-Served-By-*`, que
`servedBy` sea el último campo del JSON, y cuenta cuántas respuestas dio cada réplica. Las carpetas siguen flujos
completos: retirar y reingresar un producto, cambiar un precio y repetirlo con la misma clave, crear una reseña y ver el
resumen, recorrer el árbol.

## Balanceo y middleware `servedBy`

### Cómo se reparte el tráfico

Swarm publica el puerto 8080 con su balanceador (ingress). Cuando llega una conexión nueva, la manda a una de las
réplicas que están vivas, y la siguiente conexión va a otra. Si una réplica se cae, deja de recibir tráfico hasta que
Swarm crea su reemplazo. El reparto es por conexión y no por petición: Postman reutiliza la conexión, por eso varias
peticiones seguidas pueden caer en la misma réplica.

### Cómo sé qué réplica respondió

Hice [ServidoPorMiddleware](Shared/Middleware/ServidoPorMiddleware.cs) para que cada respuesta de `/api` diga quién la
atendió:

- Agrega los headers `X-Served-By-Host` (el nombre del contenedor) y `X-Served-By-IP` (la IP que Docker le dio).
- Agrega el campo `servedBy` al final del JSON:

```json
{
  "success": true,
  "result": { "...": "..." },
  "message": "...",
  "servedBy": { "ip": "10.0.1.4", "host": "api-2" }
}
```

`/health` y `/swagger` no lo llevan, porque no son de la API.

Lo hice con un middleware y no en cada controller por dos razones:

1. **Lo escribo una sola vez** y sirve para los 21 endpoints.
2. **También les llega a los errores.** Cuando se lanza una excepción, el controller nunca llega a su `return`. El
   middleware envuelve toda la petición, así que ve la respuesta final, sea de éxito o de error. Por eso en
   [Program.cs](Program.cs) va antes que `ReglaNegocioMiddleware`.

Para poder agregar `servedBy` al final, el middleware no deja que la respuesta salga directo al cliente. La guarda
primero en memoria (`MemoryStream`), le agrega el campo, recalcula el `Content-Length` y solo entonces la envía.

### Una IP por réplica

Con las 5 réplicas arriba, cada `curl` abre una conexión nueva y cae en la siguiente réplica:

```bash
for i in 1 2 3 4 5 6; do
  curl -s -D - -o /dev/null -H "Authorization: Bearer $TOKEN" -H "Origin: http://localhost" \
    http://localhost:8080/api/v1/monedas | grep -i x-served-by
done
```

| Réplica | IP |
|---|---|
| api-1 | 10.0.1.3 |
| api-2 | 10.0.1.4 |
| api-3 | 10.0.1.5 |
| api-4 | 10.0.1.9 |
| api-5 | 10.0.1.10 |

Las 5 respondieron, cada una con su IP, y la sexta petición volvió a api-4. Captura:
[IP por réplica](docs/evidencias/04-ip-por-replica.png).

## Prueba de balanceo y de fallo

Con 5 réplicas corrí la colección en el Runner (3 iteraciones, 519 pruebas). A mitad de la corrida eliminé una réplica:

```bash
docker rm -f $(docker ps -q --filter name=semillero_api.2)
```

| Corrida | Pruebas | Fallidas | Tiempo promedio |
|---|---|---|---|
| Normal | 519 | 0 | 27 ms |
| Eliminando `api-2` | 519 | 0 | 18 ms |

Reparto en la corrida con fallo: api-1 34, **api-2 23**, api-3 32, api-4 34, api-5 34.

- Las 5 réplicas atendieron. No es un reparto exacto porque Swarm balancea por conexión y Postman reutiliza conexiones.
- Swarm marcó la réplica eliminada como `Failed` con `exit (137)` (SIGKILL) y creó otra en un segundo, por la
  `restart_policy`.
- Ninguna prueba falló. `api-2` atendió menos porque mientras estuvo caída su tráfico se fue a las otras cuatro.

Capturas: [Runner normal](docs/evidencias/01-runner-sin-fallo.png),
[réplica eliminada y recreada](docs/evidencias/02-replica-eliminada-y-recreada.png),
[Runner con la réplica eliminada](docs/evidencias/03-runner-con-replica-eliminada.png),
[IP por réplica](docs/evidencias/04-ip-por-replica.png).

## Seguridad

No hay secretos en el repositorio ni en la imagen: `appsettings.json` solo tiene `SET_VIA_ENV`, `launchSettings.json`
está en `.gitignore` y `.dockerignore`, el PAT entra como secret de BuildKit, y la contraseña y el JWT llegan como
secrets de Swarm. El contenedor corre con el usuario `app`, no root. Todo el SQL va con parámetros.

## Decisiones

- [Patrón State dentro de `Models/`](docs/decisions/2026-12-22_lifecycle-state-pattern-in-models.md)
- [Docker Swarm sobre Docker Desktop](docs/decisions/2026-12-27_swarm-en-docker-desktop.md)
- [La base de datos queda fuera del stack](docs/decisions/2026-12-27_base-de-datos-fuera-del-stack.md)
