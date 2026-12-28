# Catálogo internacional (semillero_catalogo_api)

API en .NET 10 sobre AdventureWorks, hecha con Optiplant.Core. Maneja el catálogo de productos: su ciclo de vida, los
precios y el margen, varias monedas e idiomas, reseñas y el árbol de categorías. Corre en Docker Swarm con varias
réplicas, y cada respuesta dice qué réplica la atendió (`servedBy`).

No agregué tablas ni columnas: todo sale de las tablas que ya trae AdventureWorks.

Más detalle de cómo está construido por dentro: [docs/OVERVIEW.md](docs/OVERVIEW.md).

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

## Endpoints

Todos empiezan por `/api/v1` y piden token JWT. El detalle de cada uno está en [docs/api/](docs/api/).

| Feature | Endpoints |
|---|---|
| [CicloVida](docs/api/CicloVida.md) | `GET productos/{id}/ciclo-vida`, `POST productos/{id}/retiro`, `POST productos/{id}/reingreso`, `POST productos/{id}/descontinuacion`, `GET catalogo/ciclo-vida` |
| [Monedas](docs/api/Monedas.md) | `GET monedas`, `GET monedas/{codigo}/tasa?fecha=` |
| [Precios](docs/api/Precios.md) | `GET productos/{id}/precios`, `POST productos/{id}/precios`, `POST productos/{id}/precios/simulacion`, `GET productos/{id}/precios/conversion?moneda=&fecha=`, `GET productos/{id}/precios/margen`, `GET precios/alertas-margen?porcentaje=` |
| [Reseñas](docs/api/Resenas.md) | `POST productos/{id}/resenas`, `GET productos/{id}/resenas`, `GET productos/{id}/resenas/resumen`, `GET resenas/mejor-valorados?top=&minimo=` |
| [Catálogo](docs/api/Catalogo.md) | `GET catalogo/arbol`, `GET catalogo/categorias/{id}`, `GET catalogo/productos/{id}?idioma=`, `GET catalogo/idiomas` |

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
DOCKER_BUILDKIT=1 docker build --secret id=nuget_pat,env=OPC_NUGET_PAT -t semillero-catalogo-api:1.0 .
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
[Runner con la réplica eliminada](docs/evidencias/03-runner-con-replica-eliminada.png).

## Seguridad

No hay secretos en el repositorio ni en la imagen: `appsettings.json` solo tiene `SET_VIA_ENV`, `launchSettings.json`
está en `.gitignore` y `.dockerignore`, el PAT entra como secret de BuildKit, y la contraseña y el JWT llegan como
secrets de Swarm. El contenedor corre con el usuario `app`, no root. Todo el SQL va con parámetros.

## Decisiones

- [Patrón State dentro de `Models/`](docs/decisions/2026-12-22_lifecycle-state-pattern-in-models.md)
- [Docker Swarm sobre Docker Desktop](docs/decisions/2026-12-27_swarm-en-docker-desktop.md)
- [La base de datos queda fuera del stack](docs/decisions/2026-12-27_base-de-datos-fuera-del-stack.md)
