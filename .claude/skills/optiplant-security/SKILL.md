---
name: optiplant-security
description: "Use when: escribiendo SQL, manejando secretos, JWT, logging, autenticación o capturando excepciones en el backend .NET de Optiplant, o tocando el MCP de un backend (/mcp, tools MCP, sección Mcp). Covers: parametrización SQL, secretos desde env vars, logging seguro, UserAuthFilter, manejo de excepciones, dependencias de seguridad y las reglas de seguridad del MCP (identidad solo del token, sin reenviar el token de Claude, sin /mcp abierto, sin stdio, sin coincidencia aproximada en escrituras, logs sin contenido). Trigger keywords: SQL injection, parametrización, query, secret, hardcoded, PII, connection string, JWT secret, throw ex, log de token, UserAuthFilter, SkipUserAuth, MCP, /mcp, tool MCP, userId en una tool, token passthrough, apiExecution, stdio, ModelContextProtocol log."
---

# Optiplant.Core — Security Rules

Este skill codifica las 9 reglas de seguridad **no negociables** del framework `Optiplant.Core`. Cualquier código que toque SQL, secretos, tokens, logs o excepciones **debe** cumplirlas. El equipo rechaza en code review (y SonarQube marca como Blocker) todo PR que las viole.

---

## 1. Cuándo aplicar este skill

- Cuando escribas SQL parametrizado usando `DbExecutor.Execute(...)`.
- Cuando manipules `JWT_SECRET_KEY`, connection strings, keys de S3, credenciales SMTP.
- Cuando agregues un `ILogger.Log*(...)` que pueda tocar datos sensibles.
- Cuando crees un controller, filter, middleware o servicio que toque autenticación.
- Cuando escribas `try/catch` de cualquier tipo.
- Cuando agregues o actualices una dependencia de seguridad en el `.csproj`.
- Cuando toques el MCP de un backend: una tool, la sección `Mcp`, la regla de acceso o el destino de auditoría (R9).

**NO aplicar** este skill a:
- Decisiones de UX/frontend.
- Mensajes de error localizados (eso es tarea de `IResponseBuilder`).

---

## 2. Dependencias reales del framework

| Área | Tipo / archivo | Nota |
|---|---|---|
| Parametrización SQL | `DbExecutor.Execute(conn, query, parameters)` — `Services/DataAccess/Services/DbExecutor/DbExecutor.cs` | Los parámetros se pasan por `Dictionary<string, object>`. |
| JWT secret | `JwtService` — `Services/Auth/Services/JwtCustomService.cs` línea 19 | Lee `Environment.GetEnvironmentVariable("JWT_SECRET_KEY")`. |
| Bootstrap JWT | `AddJwtAuthentication` — `Extensions/AddJwtAuthentication.cs` | Tira `MissingJwtSecretException` si falta la env var. |
| Filtro de auth | `UserAuthFilter` — `Filters/UserAuthFilter.cs` | Registrado globalmente en `OptiplantCoreExtensions`. |
| Middleware de errores | `ExceptionHandlingMiddleware` — `Middlewares/ExceptionHandlingMiddleware.cs` | **Único** lugar donde se atrapa `Exception`. |
| Excepción secret faltante | `MissingJwtSecretException` — `Exceptions/Auth/MissingJwtSecretException.cs` | `ErrorCode = "JWT_SECRET_MISSING"`. |

---

## 3. Registro / DI relevante

El filtro global `UserAuthFilter` ya está registrado en `OptiplantCoreExtensions.AddOptiplantCore()`:

```csharp
services.AddControllers(options =>
{
    options.Filters.Add<UserAuthFilter>();
    options.Filters.Add<JsonFilter>();
});
services.AddJwtAuthentication(); // valida JWT_SECRET_KEY en bootstrap
```

Los consumidores del NuGet **no** deben desregistrar estos filtros. Si una ruta necesita saltarse la auth, usa `[SkipUserAuth]` como opt-in puntual.

---

## 4. Patrones de uso

### ✅ Parametrización SQL (regla R1)

```csharp
int userId = 42;
string status = context.Request.Query["status"];

var users = DbExecutor.Execute(
    connection,
    "SELECT Id, Name FROM Users WHERE Id = @id AND Status = @status",
    new Dictionary<string, object>
    {
        ["@id"] = userId,
        ["@status"] = status
    }
).Reader().ToListDto<UserDto>();
```

### ❌ Concatenación / interpolación con input

```csharp
// ❌ interpolación — SQL injection aunque el nombre parezca seguro
var sql = $"SELECT * FROM Users WHERE Name = '{name}'";
// ❌ concatenación — incluso si id es int, es inaceptable por convención
var sql2 = "SELECT * FROM Users WHERE Id = " + id;
// ❌ string.Format — misma clase de error
var sql3 = string.Format("DELETE FROM Users WHERE Email = '{0}'", email);
```

### ✅ Excepción controlada: identificador tipado (regla R2)

Permitido **solo** cuando el valor es un identificador (tabla/columna/schema) proveniente de una fuente cerrada que la IA/programador no puede contaminar con input externo:

```csharp
// ✅ const string dentro del mismo archivo
private const string AuditTable = "dbo.LoginAudit";
var sql = $"INSERT INTO {AuditTable} (UserId, At) VALUES (@uid, @at)";

// ✅ nameof sobre una propiedad sellada del DTO
var sql2 = $"SELECT {nameof(UserDto.Email)} FROM Users WHERE Id = @id";

// ✅ enum cerrado del framework
public enum SortField { CreatedAt, UpdatedAt }
var column = sort == SortField.CreatedAt ? "created_at" : "updated_at";
var sql3 = $"SELECT * FROM Orders ORDER BY {column}";
```

### ❌ Interpolación con valores vivos

```csharp
// ❌ valor del body — clásico SQLi
var col = request.SortColumn;
var sql = $"SELECT * FROM Users ORDER BY {col}";

// ❌ claim del JWT — el token puede venir manipulado
var tenant = httpContext.User.FindFirst("tenant")!.Value;
var sql2 = $"SELECT * FROM {tenant}.Users";

// ❌ valor leído de BD usado como tabla
var tableName = DbExecutor.Execute(conn, "SELECT target FROM jobs").Scalar<string>()!;
var sql3 = $"TRUNCATE TABLE {tableName}";
```

### ✅ Secretos desde configuración (regla R3)

Patrón canónico en `JwtService` (línea 19):

```csharp
private readonly string _secretKey =
    Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
    ?? throw new MissingJwtSecretException();
```

O vía `IOptions<T>` cuando viene de `appsettings`:

```csharp
public RedisClient(IOptions<RedisOptions> options)
{
    _connectionString = options.Value.ConnectionString
        ?? throw new InvalidOperationException("Redis:ConnectionString no configurado.");
}
```

### ❌ Secretos hardcoded

```csharp
// ❌ literal
private const string JwtKey = "my-super-secret-key-do-not-use";

// ❌ fallback "dev-friendly"
var secret = Environment.GetEnvironmentVariable("JWT_SECRET_KEY") ?? "dev-secret-123";

// ❌ connection string literal
var conn = "Server=prod-db;User=sa;Password=Admin123;";
```

### ✅ Logging seguro con structured logging (regla R4)

```csharp
_logger.LogInformation(
    "Login exitoso para {UserId} desde {Origin} correlation={CorrelationId}",
    user.ID_user, origin, correlationId);

_logger.LogWarning(
    "Fallo de validación JWT correlation={CorrelationId} errorCode={ErrorCode}",
    correlationId, "JWT_INVALID");
```

### ❌ Logging inseguro

```csharp
// ❌ token completo
_logger.LogInformation($"Token recibido: {jwt}");

// ❌ body de login
_logger.LogDebug("Login payload: {Body}", await reader.ReadToEndAsync());

// ❌ connection string
_logger.LogError("No puedo conectar: {Conn}", _connectionString);

// ❌ PII
_logger.LogInformation("User {Email} {Phone} {Dni}", user.Email, user.Phone, user.Dni);

// ❌ string interpolation (pierde structured logging + templates)
_logger.LogInformation($"User {user.ID_user} did X");
```

### ✅ Auth por defecto + opt-out (regla R5)

```csharp
// ✅ Por defecto todo endpoint pasa por UserAuthFilter
[HttpGet("{id}")] public async Task<IActionResult> Get(int id) => ...;

// ✅ Opt-out puntual con justificación
[SkipUserAuth] [HttpGet("health")]
public IActionResult Health() => Ok(new { status = "ok" });

// ❌ Jamás remover el filtro global
services.AddControllers(o => { o.Filters.Clear(); });
```

### ✅ Validación en el borde (regla R6)

```csharp
public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = default!;
    [Required, MinLength(8)] public string Password { get; set; } = default!;
}

[HttpPost("login")]
public async Task<IActionResult> Login([FromBody] LoginRequest req)
{
    if (!ModelState.IsValid) return BadRequest(ModelState);
    // el servicio asume inputs válidos
}
```

### ✅ / ❌ Manejo de excepciones (regla R7)

```csharp
// ✅ re-throw preservando stack
catch (SessionException) { throw; }

// ✅ wrap con innerException (ver skill optiplant-exceptions)
catch (Exception ex) { throw new JwtConfigurationException("No se pudo cargar JWT.", ex); }

// ❌ destruye el stack
catch (SessionException ex) { throw ex; }

// ❌ atrapar Exception fuera de ExceptionHandlingMiddleware
catch (Exception) { return BadRequest("Falló"); }

// ❌ exponer ex.Message / StackTrace al cliente
return StatusCode(500, new { error = ex.Message, stack = ex.StackTrace });
```

---

## 5. Configuración esperada

| Variable | Origen | Consumidor |
|---|---|---|
| `JWT_SECRET_KEY` | env var | `JwtService` ctor + `AddJwtAuthentication` |
| `JwtSettings:Issuer` / `Audience` / `ExpirationUnit` / `ExpirationValue` | `appsettings.*.json` | `IOptions<JwtSettings>` |
| `Database:Default` | `appsettings.*.json` | `DatabaseContextFactory` |
| `RequestLimitOptions:*` | `appsettings.*.json` | `AddRequestLimit` |

Los servicios del framework **nunca** leen `appsettings.json` directamente — usan `IOptions<T>` (regla 6.3 de CLAUDE.md). Solo los métodos `AddXxx` en `Extensions/` pueden tocar `IConfiguration`.

---

## 6. Reglas (R1–R9)

### R1 — Parametrización SQL obligatoria
Nunca concatenes ni interpoles valores de usuario en un string SQL. **Siempre** pasá los valores por el `Dictionary<string, object>` del `DbExecutor.Execute(...)`. Esto aplica incluso cuando el valor es `int`, `Guid`, o vino "validado" en otra capa — la regla es estructural, no semántica.

### R2 — Excepción controlada: interpolación solo con identificadores tipados
Está permitida la interpolación **únicamente** cuando el valor interpolado es un **identificador** (nombre de tabla, columna, schema) que proviene de una fuente **cerrada y tipada** que ningún path de ejecución puede contaminar con input externo: `const string`, `enum`, `nameof(...)`, record sellado del framework. **Prohibido** interpolar valores provenientes de `HttpContext`, body, query string, header, Claim, o resultado de una query.

### R3 — Secretos nunca hardcoded
`JWT_SECRET_KEY`, connection strings, AWS keys, contraseñas SMTP, API keys: **únicamente** desde variables de entorno o `IConfiguration` (a través de `IOptions<T>`). Está prohibido cualquier literal que parezca un secret, incluido el "fallback de desarrollo" (`?? "dev-secret"`). Si el secret falta, lanzá una `AppException` específica (ver `MissingJwtSecretException`).

### R4 — Logging seguro
Prohibido loguear: JWT completo o parcial, body de login, passwords, connection strings, tokens de S3, PII (email, teléfono, documento, nombre completo de usuario junto a otros datos personales). Permitido: correlation id, user id numérico, timestamps, `ErrorCode`, path, status. **Siempre** usar structured logging con placeholders: `_logger.LogInformation("User {UserId} did X", userId)` — nunca `$"User {userId} did X"`.

### R5 — Auth por defecto
Todo endpoint del API es autenticado vía `UserAuthFilter` (registrado globalmente). Para excluir un endpoint, usar `[SkipUserAuth]` con un comentario justificando el motivo. **Prohibido** desregistrar el filtro global, limpiar `options.Filters`, o agregar endpoints que bypaseen el pipeline de MVC. Las únicas excepciones las mapea el core en `UseModelContextProtocol`: `/mcp`, detrás de su propia política (R9), y el endpoint público de metadata `GET /.well-known/oauth-protected-resource/{**rest}` (RFC 9728), que con `PATH_BASE` sirve el documento delegando en el esquema del SDK.

### R6 — Validación en el borde
Los inputs se validan en el controller con `DataAnnotations` o `FluentValidation`. El framework asume que los servicios reciben inputs válidos, pero falla rápido con `ArgumentException` / `AppException` ante datos imposibles. Nunca confiar en que "el frontend ya validó".

### R7 — Manejo seguro de excepciones
- Nunca `throw ex;` — siempre `throw;` para preservar el stack trace.
- Nunca atrapar `Exception` salvo en `ExceptionHandlingMiddleware`.
- Nunca exponer `ex.Message`, `ex.StackTrace`, ni `ex.InnerException` en la respuesta HTTP — el `ExceptionHandlingMiddleware` ya arma la respuesta estándar vía `Results<T>.Error(...)`.
- Envolver siempre la causa raíz en el `innerException` cuando se hace wrap (ver skill `optiplant-exceptions`).

### R8 — Dependencias de seguridad
- No downgradear `Microsoft.AspNetCore.Authentication.JwtBearer`, `System.IdentityModel.Tokens.Jwt`, `Microsoft.Data.SqlClient`, `Npgsql`, `System.Formats.Asn1`.
- Mantenerlas actualizadas ante CVEs — SonarQube marca CVEs conocidos.
- **No** usar librerías de terceros para criptografía. Usar `System.Security.Cryptography` del BCL.
- Minimizar dependencias transitivas (regla 6.2 de CLAUDE.md).

### R9 — MCP
El servicio MCP del core (`Services/MCPService`) trae la seguridad fija; un backend no la reimplementa ni la relaja
(skills `optiplant-mcp` y `optiplant-mcp-tools`). Está **prohibido**:
- `[SkipUserAuth]` o tokens `apiExecution` para que el MCP llame a la API propia: la tool llama a los servicios del
  backend dentro del proceso.
- Reenviar el token de Claude a otra API (*token passthrough*): el token es solo para su audiencia (`aud` = la URL
  canónica).
- Fabricar tokens con `JWT_SECRET_KEY` para el MCP: solo valen los de SuiteAuth.
- `userId`, `idUsuario` o un equivalente como argumento de una tool, también dentro de un objeto o con
  `[JsonPropertyName]`: la persona sale de `ICallerIdentity`.
- `/mcp` sin token, también en `Development`, y el transporte stdio.
- Coincidencia aproximada en una escritura («el primero que contenga…»): ids exactos.
- Cualquier interruptor que apague la seguridad (token, registro, auditoría, guardia de Origin).
- Logs con tokens, correos, contenido de documentos o texto libre del cliente. La categoría `ModelContextProtocol` va en
  `Information` o más: en `Trace` el SDK registra los mensajes completos.
- Mensajes de `BusinessRuleException` con datos internos: el agente los lee tal cual.
- Pintar el texto de una tool como HTML: va con `textContent`, nunca con `innerHTML` (el core no escapa `<`, `>` ni `&`).

---

## 7. Anti-patrones

```csharp
// ❌ R1: concatenación
var sql = "SELECT * FROM Users WHERE Email = '" + email + "'";

// ❌ R2: interpolación con input
var sql = $"SELECT * FROM Users ORDER BY {req.SortBy}";

// ❌ R3: secret con fallback
var key = Environment.GetEnvironmentVariable("JWT_SECRET_KEY") ?? "changeme";

// ❌ R4: token en logs
_logger.LogInformation("Authorized with {Token}", httpContext.Request.Headers.Authorization);

// ❌ R5: endpoint sin pasar por MVC
app.MapGet("/internal", () => "ok"); // bypasea UserAuthFilter

// ❌ R6: confiar en el frontend
public void Transfer(int from, int to, decimal amount) => ...; // sin validar

// ❌ R7: destruye stack
catch (Exception ex) { throw ex; }

// ❌ R7: expone ex.Message
return StatusCode(500, ex.ToString());

// ❌ R8: dependencia de cripto de terceros
// <PackageReference Include="BouncyCastle.Crypto" ... />

// ❌ R9: la persona como argumento de una tool (el arranque falla con MCP_TOOL_INVALIDA)
public static Pedidos LeerPedidos(IPedidoService pedidos, int userId) => pedidos.DeUsuario(userId);

// ❌ R9: reenviar el token de Claude a otra API
http.DefaultRequestHeaders.Add("Authorization", httpContext.Request.Headers.Authorization.ToString());

// ❌ R9: contenido en el log
_logger.LogInformation("Tool leer_pagina devolvió {Texto}", pagina.Markdown);
```

---

## 8. Checklist antes de mergear

- [ ] Todo SQL usa `DbExecutor.Execute(conn, sql, dictionary)` con parámetros `@name`.
- [ ] No hay `$"..."` ni `"..." + valor` dentro de strings SQL con input externo.
- [ ] Los identificadores interpolados provienen de `const`, `enum` o `nameof`.
- [ ] Ningún secret aparece como literal ni como fallback `?? "..."`.
- [ ] Los `ILogger` usan placeholders estructurados, no interpolación.
- [ ] Ningún log incluye tokens, bodies de login, connection strings ni PII.
- [ ] Los endpoints nuevos pasan por `UserAuthFilter` salvo `[SkipUserAuth]` justificado.
- [ ] Los inputs están validados con `DataAnnotations` en el controller.
- [ ] No hay `throw ex;` ni `catch (Exception)` fuera de `ExceptionHandlingMiddleware`.
- [ ] Las excepciones que envuelven causa raíz pasan `innerException`.
- [ ] No se agregaron libs de cripto de terceros.
- [ ] SonarQube no reporta issues Blocker ni Critical (regla 8 de CLAUDE.md).
- [ ] MCP: ninguna tool recibe identidad, nada reenvía el token de Claude, ningún log lleva contenido y
      `ModelContextProtocol` no está en `Trace` fuera de una máquina local (R9).

---

## 9. Skills relacionados

- `optiplant-exceptions` — jerarquía de `AppException`, cómo lanzar/envolver excepciones.
- `optiplant-helpers` — uso correcto de `DbExecutor` para SQL parametrizado.
- `optiplant-context` — acceso a base de datos vía `IDatabaseContext`.
- `optiplant-di-registration` — cómo registrar servicios con secretos vía `IOptions<T>`.
- `optiplant-mcp` y `optiplant-mcp-tools` — el MCP de un backend y sus tools (R9).
