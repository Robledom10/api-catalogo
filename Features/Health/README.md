# Health

Sondas de vida y de preparación para orquestadores y balanceadores
(Docker, Kubernetes). Se implementan con los **health checks de ASP.NET
Core** mapeados como *endpoints mínimos*, no como controlador MVC.

## Contrato

| Propiedad        | Valor                                                              |
|------------------|--------------------------------------------------------------------|
| Rutas            | `GET /health/live` y `GET /health/ready`                           |
| Autenticación    | Ninguna. No pasa por `UserAuthFilter` ni lleva `[SkipUserAuth]`    |
| Efecto en BD     | Ninguno. No escribe en `login_tracking`                            |
| Origin           | `/health` está en `Origin:ExcludedPaths`, así que no exige `Origin`|
| Registro         | `AddHealthFeature()` y `MapHealthFeature()` en `HealthExtensions.cs` |
| Dockerfile       | `HEALTHCHECK` sobre `/health/live`                                 |

> Las sondas no usan `[SkipUserAuth]`: ese atributo activa el flujo de
> auditoría externa y `TrackingLoginMiddleware` escribiría una fila en
> `login_tracking` por cada llamada (unas 8.640 filas al día por réplica con
> una sonda cada 10 segundos). Un endpoint mínimo no tiene el metadato del
> atributo y queda fuera de ese flujo.

## `GET /health/live`

Liveness: no ejecuta ninguna comprobación; responde `200 Healthy` si el
proceso atiende peticiones.

```bash
curl -fsS http://localhost:8080/health/live
```

```text
Healthy
```

## `GET /health/ready`

Readiness: ejecuta solo las comprobaciones registradas con la etiqueta
`ready` (`HealthExtensions.ReadyTag`). Sin comprobaciones registradas
responde `200 Healthy`; si alguna falla, `503 Unhealthy`.

```bash
curl -fsS http://localhost:8080/health/ready
```

Para añadir una dependencia a la preparación, regístrala con la etiqueta:

```csharp
services.AddHealthChecks()
    .AddCheck<MiComprobacion>("mi-dependencia", tags: new[] { HealthExtensions.ReadyTag });
```

## Estructura

```text
Features/Health/
├── HealthExtensions.cs   AddHealthFeature() y MapHealthFeature()
└── README.md             este archivo
```

No tiene subcarpetas porque no hay controlador, servicio ni DTO: la
respuesta es el texto estándar del middleware de health checks.
