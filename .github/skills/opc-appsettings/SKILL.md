---
name: opc-appsettings
description: "Use when: editing appsettings.json in an semillero_catalogo_api project, wiring a new Optiplant.Core feature (AddS3FileService, AddRedisServices, AddOptiplantWebSocket, AddModelContextProtocolFeature, extra DB connection, Email), debugging a startup failure that mentions JwtConfigurationException / MissingJwtSecretException / NotSupportedException / NullReferenceException / OptionsValidationException (Mcp:*) / McpConfigurationException from Optiplant.Core. Covers: the 5 MANDATORY sections, the 4 opt-in sections (S3, Redis, WebSocket, Mcp), environment variables, Development-vs-Production behaviour, and the iron rule that configuration and code travel together in the same commit. Trigger keywords: appsettings, appsettings.json, configuration, JwtSettings, Database Provider, Origin, Email, RequestLimitOptions, AWS S3, Redis, WebSocket, Mcp, Mcp:Resource, CanonicalUrl, Mcp:Suite, AllowedOrigins, JWT_SECRET_KEY, PATH_BASE, env var, environment variable, IConfiguration."
---

# semillero_catalogo_api — Configuration contract

This skill is the **iron rule** for `appsettings.json` in any project
scaffolded from `dotnet new opc`. It applies to consumers of
Optiplant.Core, not to the framework itself.

---

## 1. The rule

> **Every time you wire a framework feature (`AddS3FileService`,
> `AddRedisServices`, `AddOptiplantWebSocket`, `AddOptiplantEmail`, an
> extra DB connection, anything that reads `IConfiguration`) you MUST
> add the matching `appsettings.json` section in the same commit.
> Configuration and code travel together.**

Why this rule exists:
- The framework's opt-in features read config **without defaults** for
  required keys and throw at startup when missing.
- Misconfigurations on `Origin` do not appear in Development because
  `OriginMiddleware` bypasses the whitelist locally — they fail only in
  Production, at the worst possible time.
- A PR that adds `AddRedisServices()` but no `Redis:Connection` breaks
  every environment the next time it boots.

Code review rejects any PR that wires a framework feature without the
matching config update.

---

## 2. The five MANDATORY sections

These are consumed by `builder.AddOptiplantCoreWithUrls()`. The process
fails fast if any of them is missing or malformed.

### 2.1 `Database` — `NotSupportedException` if missing

```json
"Database": {
  "Provider": "SqlServer",
  "Default": "Server=...;Database=...;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True;"
}
```

- `Database:Provider` — `"SqlServer"` or `"PostgreSql"`. Any other value
  → `NotSupportedException` at first call to `IDatabaseContextFactory.Create(...)`.
- `Database:Default` — main connection string.
- `Database:<Other>` — add extra named connections and pass the name to
  `_factory.Create("Other")`.

### 2.2 `JwtSettings` — `JwtConfigurationException` if missing

```json
"JwtSettings": {
  "Issuer": "optiplant",
  "Audience": "optiplant",
  "ExpirationValue": "8",
  "ExpirationUnit": "Hours"
}
```

- `ExpirationValue` is a **string**, not a number — the framework parses
  it at runtime.
- `ExpirationUnit` is one of `"Minutes"`, `"Hours"`, `"Days"`.
- The signing key does **not** live here. It comes from the
  `JWT_SECRET_KEY` environment variable (≥32 chars). Missing key →
  `MissingJwtSecretException`.

### 2.3 `Origin` — silent in Dev, lethal in Prod

```json
"Origin": {
  "Protocols":       [ "https" ],
  "Domains":         [ "api.example.com", "localhost" ],
  "Headers":         [ "Content-Type", "Authorization" ],
  "Methods":         [ "GET", "POST", "PUT", "DELETE" ],
  "AllowCredentials": true
}
```

Enforced by `OriginMiddleware` in Production. In Development the
middleware **short-circuits** and permits everything — a misconfiguration
will only surface once the image is deployed. Audit this section before
every release.

### 2.4 `Email` — SMTP data comes from DB, but these two keys are read from config

```json
"Email": {
  "logoApp": "",
  "NameApp": "semillero_catalogo_api"
}
```

- `logoApp` — logo key used in the exception-notification HTML template.
- `NameApp` — product name shown in email subjects and footers.
- SMTP host/port/credentials are loaded at runtime from the database
  table `cuentasCorreos`. Do **not** try to wire them here.

### 2.5 `RequestLimitOptions` — strings, not integers

```json
"RequestLimitOptions": {
  "RequestLimit":        "10",
  "TimeWindowInSeconds": "60"
}
```

Override per-action with `[CustomRequestLimit]`. Historical quirk: the
values bind as strings even though they represent numbers.

---

## 3. The four OPT-IN sections

Only add these when the matching framework feature is actually wired.
Add **both** the `AddX()` call and the config in the same commit.

### 3.1 S3 — `AWS:S3`

Wired by:

```csharp
services.AddS3FileService(); // reads "AWS:S3" by default
```

Mandatory config (validated with data annotations at startup):

```json
"AWS": {
  "S3": {
    "BucketName":      "my-bucket",
    "Region":          "UsEast1",
    "AccessKey":       "",
    "SecretKey":       "",
    "ServiceUrl":      "https://s3.bhs.io.cloud.ovh.net/",
    "KeyPrefix":       "uploads/",
    "ForcePathStyle":  true,
    "ExpirationHours": 1
  }
}
```

- `BucketName`, `AccessKey`, `SecretKey` are **required** — startup
  throws if any is missing.
- `ServiceUrl` + `ForcePathStyle=true` are required for MinIO / OVH.
- `AccessKey` / `SecretKey` should come from env vars in real
  deployments, not literal JSON. Use env-var substitution or move them
  to a secret manager.

Read `optiplant-s3` before touching this section.

### 3.2 Redis — `Redis`

Wired by:

```csharp
services.AddRedisServices();
```

Mandatory config:

```json
"Redis": {
  "Connection": "localhost:6379"
}
```

Missing `Connection` → `NullReferenceException` the first time the
cache is touched.

Read `optiplant-redis` before wiring.

### 3.3 WebSocket — `WebSocket`

Wired by:

```csharp
services.AddOptiplantWebSocket(options =>
{
    options.RequireAuthentication = true;
});
app.UseOptiplantWebSocket();
```

Config is **optional** (all keys have sane defaults) but override when
you need specific limits:

```json
"WebSocket": {
  "BufferSize":               4096,
  "PingIntervalSeconds":      30,
  "ConnectionTimeoutSeconds": 120,
  "MaxConnections":           1000,
  "MaxPendingMessages":       100,
  "RequireAuthentication":    true,
  "CleanupIntervalSeconds":   60
}
```

Read `optiplant-websocket` before wiring.

### 3.4 MCP — `Mcp`

Se activa con:

```csharp
builder.Services.AddModelContextProtocolFeature(builder.Configuration);
app.UseModelContextProtocol();   // y app.UseAuthorization() después de app.UseOptiplantCore()
```

```json
"Mcp": {
  "Enabled": false,
  "Suite": "OPTIPLAN_WORKSPACE",
  "Server": { "Name": "inventario", "Version": "1.0.0", "EnableApps": false },
  "Resource": {
    "CanonicalUrl": "SET_VIA_ENV",
    "Issuer": "SET_VIA_ENV",
    "Scopes": [ "inv:leer" ]
  },
  "AllowedOrigins": []
},
"Logging": { "LogLevel": { "ModelContextProtocol": "Information" } }
```

- Con `Enabled = false` la sección no se valida y `/mcp` no existe. Con `Enabled = true` se valida al arrancar y un
  valor inválido detiene la API (`OptionsValidationException`, el mensaje empieza por la clave).
- `Suite`: la base de la Suite; debe ser `DB_NAME()` de `Database:Default`.
- `Server:Name`: obligatorio. `Server:EnableApps` queda en `false`: MCP Apps no está soportado en la fase 2 y con `true`
  la API no arranca (`Mcp:Server:EnableApps debe ser false: MCP Apps no está soportado en la fase 2.`).
- `Resource:CanonicalUrl`: `https://<host público>/mcp`, sin barra final. `Resource:Issuer`: el emisor de SuiteAuth, con
  su barra final; un host local solo arranca en Development. Los dos por variable de entorno.
- `Resource:Scopes`: `<prefijo>:<nivel>` (`leer`, `escribir`, `eliminar`), no vacía, igual a los niveles del alta en
  `oauth.recursos`. Lleva el nivel de cada clase de tool que haya (`leer` para las de lectura, `escribir` para las de
  escritura, `eliminar` para las destructivas): una tool sin el scope de su nivel no arranca (`MCP_TOOL_INVALIDA`).
- `AllowedOrigins`: orígenes exactos de navegador (`http(s)://host[:puerto]`). Vacía por defecto; Claude no manda
  `Origin`.
- `ModelContextProtocol` en `Information` o más: en `Trace` el SDK registra los mensajes completos.
- No agregues rutas MCP a `Origin:ExcludedPaths`: el core las excluye solo.
- Con `Enabled = true`, además del `appsettings`, el MCP necesita su alta en `oauth.recursos` o la API no arranca
  (`MCP_REGISTRO_NO_COINCIDE`).

Read `optiplant-mcp` before wiring.

---

## 4. Environment variables

| Variable                | Required | Read by                              | If missing                     |
|-------------------------|:--------:|--------------------------------------|--------------------------------|
| `JWT_SECRET_KEY`        | ✅        | `AddJwtAuthentication` (signing key) | `MissingJwtSecretException`    |
| `ASPNETCORE_ENVIRONMENT`| ✅        | Entire framework (dev vs prod)       | Defaults to `Production`       |
| `OPC_NUGET_PAT`         | ✅ build  | `dotnet restore`                     | Restore fails                  |
| `ASPNETCORE_URLS`       | ❌        | Kestrel                              | Framework default              |
| `PATH_BASE`             | ❌        | `UsePathBase(...)` y la guardia de Origin del MCP | No path base applied |
| `Mcp__Enabled`          | ❌        | `AddModelContextProtocolFeature`     | MCP apagado (`/mcp` no existe) |
| `Mcp__Resource__CanonicalUrl` | ✅ con MCP | `McpBearer` (`aud`) y la metadata | `OptionsValidationException` |
| `Mcp__Resource__Issuer` | ✅ con MCP | `McpBearer` (`iss`, JWKS)           | `OptionsValidationException`   |

**Never** commit `JWT_SECRET_KEY`, PATs, S3 secret keys or DB passwords
to `appsettings.json`. For Docker use `-e`, for Kubernetes use
`Secret`, for local dev use `setx` / `export`.

---

## 5. Development vs Production behaviour (frequent surprise)

`ASPNETCORE_ENVIRONMENT=Development` short-circuits several framework
checks that are the whole point of `appsettings.json`:

| Area               | Development                                          | Production                          |
|--------------------|------------------------------------------------------|-------------------------------------|
| JWT validation     | `UserAuthFilter` **bypassed** — `[Authorize]` is a no-op | Enforced for every `[Authorize]`    |
| Origin / CORS      | Every protocol / domain / header / method allowed    | Strict whitelist from `Origin:...`  |
| Swagger            | Exposed at `/swagger`                                | Not exposed                         |
| DetailedErrors     | Stack traces in the response envelope                | Generic error envelope only         |
| MCP (`/mcp`)       | **Igual que en Production:** exige token y lo valida estricto | Exige token y lo valida estricto |

**Consequence:** A missing `[Authorize]`, a broken `Origin` whitelist, a
typo in `JwtSettings` — none of these will surface locally. Run a
Production-mode smoke test before every release:

```bash
ASPNETCORE_ENVIRONMENT=Production dotnet run
```

---

## 6. Checklist before committing

- [ ] Every new `services.AddX(...)` call has a matching section in
      `appsettings.json` in the **same commit**.
- [ ] No secret in `appsettings.json` — only placeholders or non-sensitive defaults.
- [ ] `JwtSettings.ExpirationValue` is a **string**, `RequestLimitOptions.*`
      are **strings**.
- [ ] `Origin.Domains` reflects the real production domains, not a dev placeholder.
- [ ] `Database:Provider` matches the actual engine and the connection
      string format.
- [ ] `Email:NameApp` has been changed from the default template value.
- [ ] If you added a DB connection, you tested `IDatabaseContextFactory.Create("<name>")` locally.
- [ ] If you added an opt-in feature, you read the matching
      `optiplant-<feature>` skill before wiring it.
- [ ] Si activaste el MCP: la sección `Mcp` está, `CanonicalUrl` e `Issuer` llegan por
      variable de entorno en cada ambiente, `Resource:Scopes` es igual a los niveles del
      registro y `ModelContextProtocol` registra en `Information` o más.
