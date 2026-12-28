---
name: optiplant-response
description: "Use when: devolviendo datos desde un controller, formateando errores de validación, o definiendo el contrato de respuesta HTTP estándar en las APIs consumidoras de Optiplant.Core. Cubre IResponseBuilder, el envelope Response<T>, el helper Results<T> y el flujo del correlation id. Trigger keywords: IResponseBuilder, Response<T>, envelope, Ok, ValidationError, controller response, correlation id respuesta, Results<T>."
---

# Optiplant.Core — Response (Envelope estándar)

Todos los controllers de las APIs que consumen `Optiplant.Core` **deben** devolver sus respuestas a través de `IResponseBuilder`. No hay excepciones: ni `Ok(data)` pelado, ni POCOs anónimos, ni `Response<T>` construido a mano. El framework define un único envelope — respetarlo es lo que permite a los frontends consumir todas las APIs de Optiplant con un solo contrato.

---

## 1. When to use / When NOT to use

**Use esta capa cuando:**
- Un controller devuelve datos de éxito al cliente.
- Un controller necesita devolver un error de validación con un diccionario de campos inválidos.
- Un controller necesita devolver un error con status code no-200 por una regla de negocio.

**NO use esta capa cuando:**
- Estás tirando una excepción de dominio → `throw new MiDominioException()`. El `ExceptionHandlingMiddleware` ya formatea el error con el mismo envelope via `Results<T>.Error(...)`.
- Estás devolviendo un binario (archivo, PDF, S3 stream) → usá `FileStreamResult` / `FileContentResult` directo. El envelope es solo para JSON.
- Estás sirviendo un endpoint de infra (health, metrics) → no pasa por `IResponseBuilder`, devolvé texto plano o el formato que espere tu probe.

---

## 2. Public API surface

### 2.1 `IResponseBuilder` — `Services/Response/IResponseBuilder.cs`

```csharp
public interface IResponseBuilder
{
    // 200 OK con payload envuelto en Response<T>.
    IActionResult Ok<T>(T data, string message = null);

    // Error genérico con status code configurable (default 400).
    // Usar SOLO para errores de input/reglas de negocio leves.
    // NO usar para excepciones de dominio — eso lo hace el middleware.
    IActionResult Error(string errorMessage, int statusCode = 400);

    // 400 Bad Request con Dictionary<campo, string[]> de errores de validación.
    IActionResult ValidationError(Dictionary<string, string[]> errors, string detail = null);
}
```

Implementación: `ResponseBuilder` — `Services/Response/ResponseBuilder.cs`.

### 2.2 `Response<T>` — `Services/Response/Response.cs` (el envelope)

```csharp
public class Response<T>
{
    public bool                         Success       { get; set; }
    public T?                           Result        { get; set; }   // null-omitted al serializar
    public required string              Message       { get; set; }
    public string?                      CorrelationId { get; set; }   // inyectado automáticamente
    public DateTime?                    Timestamp     { get; set; }   // UTC, inyectado automáticamente
    public Dictionary<string, string[]>? Errors       { get; set; }   // solo en ValidationError
}
```

Tiene anotaciones duales (`Newtonsoft.Json` + `System.Text.Json`) — funciona con cualquier serializer. Los campos null se omiten.

### 2.3 `Results<T>` — `Services/Response/Results.cs` (helper estático)

```csharp
Results<T>.Ok(data, message, correlationId)
Results<T>.Error(errorMessage, correlationId)
Results<T>.ValidationError(errors, detail, correlationId)
```

**No llamar desde los controllers.** El middleware lo usa para formatear errores sin pasar por DI (ej. `ExceptionHandlingMiddleware` y `AddJwtAuthentication.OnChallenge`). En un controller, siempre inyectar `IResponseBuilder`.

---

## 3. Registration & DI

Ya registrado en `OptiplantCoreExtensions.AddOptiplantCore()`:

```csharp
services.TryAddScoped<IResponseBuilder, ResponseBuilder>();
services.AddHttpContextAccessor();
services.TryAddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
```

Ciclo de vida: **Scoped** — depende de `IHttpContextAccessor` y `ICorrelationIdAccessor` (ambos Scoped). No promoverlo a Singleton: perderías el correlation id por request.

---

## 4. Usage patterns

### 4.1 Éxito con datos

```csharp
// ✅ CORRECTO
public class UsersController(IResponseBuilder response, IUserService users) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var user = await users.FindAsync(id)
                   ?? throw new UserNotFoundException(id); // el middleware lo formatea

        return response.Ok(user, "usuario encontrado");
    }
}
```

Resultado serializado:

```json
{
  "success": true,
  "result": { "id": 42, "email": "..." },
  "message": "usuario encontrado",
  "correlationId": "0HMV...",
  "timestamp": "2026-04-15T14:30:00Z"
}
```

### 4.2 Error de validación (modelo ModelState)

```csharp
// ✅ CORRECTO
[HttpPost]
public IActionResult Create([FromBody] CreateUserDto dto)
{
    if (!ModelState.IsValid)
    {
        var errors = ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        return _response.ValidationError(errors, "Datos inválidos");
    }

    var created = _users.Create(dto);
    return _response.Ok(created, "usuario creado");
}
```

### 4.3 Error de regla de negocio (sin excepción)

```csharp
// ✅ CORRECTO — error leve, sin necesidad de tirar
[HttpPost("subscribe")]
public IActionResult Subscribe(int userId)
{
    if (_billing.IsPastDue(userId))
        return _response.Error("La cuenta tiene pagos vencidos.", statusCode: 402);

    _billing.Subscribe(userId);
    return _response.Ok<object>(null, "suscripción activada");
}
```

**Regla práctica:** si el error es parte del flujo feliz alternativo → `Error(...)`. Si el error rompe un invariante del sistema → `throw AppException`.

### 4.4 Error grave → tirar, no devolver

```csharp
// ✅ CORRECTO — dejar que suba al middleware
[HttpPost("transfer")]
public IActionResult Transfer(TransferDto dto)
{
    if (!_accounts.Exists(dto.FromId))
        throw new AccountNotFoundException(dto.FromId);

    _accounts.Transfer(dto);
    return _response.Ok<object>(null, "transferencia ok");
}
```

El middleware serializa la excepción con el **mismo envelope** — el cliente nunca distingue si el error vino del controller o del middleware.

---

## 5. Configuration

Nada. No hay sección de `appsettings.json` para el response builder. Toda la configuración necesaria (correlation id, timestamp) se resuelve en runtime desde `HttpContext`.

---

## 6. Rules

1. **R1 — El controller jamás devuelve un POCO pelado.** `return Ok(user)` (sin pasar por `IResponseBuilder`) es un bug automático en code review.
2. **R2 — Nunca construir `Response<T>` a mano** con `new Response<T> { ... }`. Siempre `IResponseBuilder` (en controllers) o `Results<T>.Xxx(...)` (en middleware del framework).
3. **R3 — El `CorrelationId` nunca se pasa manualmente.** Lo inyecta `ResponseBuilder` desde `ICorrelationIdAccessor`. Si lo estás seteando a mano es porque algo está mal.
4. **R4 — Los errores de dominio NO van por `Error(...)`** — van por `throw`. La excepción entra al `ExceptionHandlingMiddleware` y sale con el mismo envelope. Usá `Error()` solo para "fallas esperadas" del flujo feliz.
5. **R5 — `ValidationError` recibe `Dictionary<string, string[]>`** — campo → lista de mensajes. No colapsar las listas a un solo string: el frontend ya sabe cómo renderizar arrays.
6. **R6 — El `message` es para humanos; el payload, para máquinas.** No meter códigos de error en `message` esperando que el frontend los parsee; si necesitás un código, usá `Errors["_code"] = new[] { "ACME_123" }` o definí una `AppException` con `ErrorCode`.
7. **R7 — `IResponseBuilder` es Scoped.** No capturarlo en un campo `static`, no meterlo en un `Singleton`. Inyección normal en el constructor del controller.

---

## 7. Anti-patterns

```csharp
// ❌ Retornar un POCO pelado
[HttpGet("{id}")]
public User Get(int id) => _users.Find(id);

// ❌ return Ok(data) — rompe el contrato
[HttpGet("{id}")]
public IActionResult Get(int id) => Ok(_users.Find(id));

// ❌ Objeto anónimo con tu propio contrato
return Ok(new { success = true, data = user, message = "ok" });

// ❌ Construir Response<T> manualmente
return Ok(new Response<User>
{
    Success = true,
    Result = user,
    Message = "ok",
    CorrelationId = Guid.NewGuid().ToString(), // además pisás el correlation id real
    Timestamp = DateTime.UtcNow
});

// ❌ Usar Results<T> directo en el controller
return Ok(Results<User>.Ok(user)); // eso es API del middleware, no del controller

// ❌ Devolver un error de dominio como Error() — perdés trazabilidad + ErrorCode
if (user is null)
    return _response.Error("Usuario no encontrado", 404); // preferí throw UserNotFoundException

// ❌ Pasar el correlation id a mano
var cid = HttpContext.TraceIdentifier;
return _response.Ok(user, $"ok {cid}"); // NO — el builder ya lo inyecta

// ❌ ValidationError con un solo string pegado
return _response.ValidationError(
    new Dictionary<string, string[]> { ["_"] = new[] { "email inválido, nombre vacío" } });
// preferí: { "email": ["inválido"], "nombre": ["obligatorio"] }
```

---

## 8. Códigos HTTP típicos

| Situación | Método | Status | Quién lo devuelve |
|---|---|---|---|
| Éxito con datos | `Ok<T>(data, message)` | 200 | Controller |
| Éxito sin datos (void) | `Ok<object>(null, message)` | 200 | Controller |
| Errores de validación (form inválido) | `ValidationError(errors, detail)` | 400 | Controller |
| Regla de negocio leve | `Error(message, 4xx)` | configurable | Controller |
| Sesión inválida / JWT expirado | *(throw `SessionException`)* | 601 | `ExceptionHandlingMiddleware` |
| Excepción de dominio | *(throw `AppException`)* | 200 con `success=false` | `ExceptionHandlingMiddleware` |
| Excepción inesperada | *(cualquier `Exception`)* | 200 con `success=false` + correo | `ExceptionHandlingMiddleware` |
| No autorizado (JwtBearer challenge) | — | 601 | `AddJwtAuthentication.OnChallenge` |

Nota: el status `601` es un código no-estándar decidido por el equipo — el frontend debe interpretarlo como "sesión inválida, redirigir a login".

---

## 9. Checklist al tocar un controller

- [ ] El constructor inyecta `IResponseBuilder` (no `IHttpContextAccessor` ni `ICorrelationIdAccessor` directos).
- [ ] Cada acción devuelve `IActionResult` vía `_response.Ok`/`Error`/`ValidationError`.
- [ ] Los errores de dominio se **tiran** (`throw new MiException()`), no se devuelven.
- [ ] No estoy creando `Response<T>` a mano.
- [ ] No estoy seteando el `CorrelationId` manualmente.
- [ ] Si introduje una nueva excepción de dominio, tiene su `ErrorCode` definido (ver skill `optiplant-exceptions`).
- [ ] El test de integración valida la forma del envelope (`success`, `result`, `message`, `correlationId`).

---

## 10. Related skills

- **optiplant-exceptions** — los errores de dominio NO se devuelven con `Error()`, se lanzan como `AppException` y el middleware los formatea con el mismo envelope.
- **optiplant-auth** — el `OnChallenge` del JwtBearer emite `Results<string>.Error("No autorizado", correlationId)`, mismo contrato que `IResponseBuilder.Error`.
- **optiplant-context** — `ICorrelationIdAccessor` vive en `Context/Accessors/` y es consumido por `ResponseBuilder` para inyectar el correlation id en cada respuesta.
