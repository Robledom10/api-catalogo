---
name: optiplant-auth
description: "Use when: generando, validando o decodificando tokens JWT, validando sesiones de usuario, protegiendo endpoints con UserAuthFilter, marcando endpoints con [SkipUserAuth] en el backend .NET de Optiplant, o decidiendo entre el modo de auth 'sesión interna con validación en BD' y el modo 'consumidor externo con auditoría en login_tracking'. Cubre IJwtService, ITokenService, IUserAuthJWT, ITraceabilityTracker, la configuración JwtSettings, la variable de entorno JWT_SECRET_KEY, las excepciones de Auth, y el comportamiento exacto de UserAuthFilter vs TrackingLoginMiddleware. Trigger keywords: JWT, token, autenticación, IJwtService, ITokenService, IUserAuthJWT, login, session, UserAuthFilter, SkipUserAuth, TrackingLoginMiddleware, login_tracking, auditoría externa, consumidor externo, JWT_SECRET_KEY."
---

# Optiplant.Core — Auth (JWT, Sesiones y UserAuthFilter)

Este skill cubre toda la capa de autenticación del framework `Optiplant.Core`. Los 4 servicios (`IJwtService`, `ITokenService`, `IUserAuthJWT`, `ITraceabilityTracker`) son la **única** forma aprobada de generar/validar JWTs y sesiones en las APIs consumidoras. No reinventar JWT handling en los controllers.

---

## 1. When to use / When NOT to use

**Use esta capa cuando:**
- Un controller de login necesita emitir un JWT a partir de credenciales validadas.
- Un servicio necesita decodificar un JWT para obtener el `UserModel` del usuario actual.
- Un endpoint debe estar protegido por sesión activa en BD (`UserAuthFilter` lo hace automáticamente).
- Una API key externa (server-to-server) necesita su propio token firmado con `(secret, keySecret)`.
- Un flujo de login necesita registrar/actualizar la traza de sesión en `T_usuario_login`.
- Estás decidiendo si un endpoint es **"interno" (usuario humano con sesión en la app)** o **"externo" (consumidor machine-to-machine con API key)** — la elección determina si marcás con `[SkipUserAuth]` o no. Ver §2.5.

**NO use esta capa cuando:**
- Querés validar un JWT a mano dentro de un controller → eso ya lo hace `UserAuthFilter`.
- Necesitás leer claims en un helper puro → no, los helpers no tienen DI; inyectá `IJwtService` en un servicio.

> ⚠️ **No confundir `[SkipUserAuth]` con `[AllowAnonymous]`.** El atributo
> NO es "endpoint sin auth" — activa un **segundo camino del pipeline**
> con side-effects distintos en BD (`INSERT INTO login_tracking` por cada
> llamada vía `TrackingLoginMiddleware`). Ver §2.5 antes de marcar algo
> con el atributo.

---

## 2. Public API surface

### 2.1 `IJwtService` — `Services/Auth/Interfaces/IJwtService.cs`

```csharp
public interface IJwtService
{
    // Emite un JWT para un usuario del sistema. Incluye claims:
    // id_user, email, username, role, id_role, id_app, name, name_and_user, correlation_id.
    string GenerateToken(UserModel user);

    // Emite un JWT para autenticación server-to-server (API keys).
    // Claims: ClaimTypes.Name=secret, correlation_id, apiExecution.
    string GenerateToken(string secret, string keySecret);

    // Decodifica un JWT y reconstruye UserModel a partir de los claims.
    // Lanza InvalidOperationException si el token está malformado.
    UserModel GetUserFromToken(string token);
}
```

Implementación: `JwtService` — `Services/Auth/Services/JwtCustomService.cs`. Usa `JwtSettings` + `JWT_SECRET_KEY` para firmar.

### 2.2 `ITokenService` — `Services/Auth/Interfaces/ITokenService.cs`

```csharp
public interface ITokenService
{
    // Valida sesión contra BD por (usuario, token, app, menu).
    // Devuelve UserModel enriquecido con acciones y env_vars.
    UserModel? ValidarToken(int id_user, string token, int id_app, int id_menu);

    // Overload sin app/menu, para validación mínima de sesión.
    UserModel? ValidarToken(int id_user, string token);

    // Valida que el usuario aún tenga acceso a la app asignada.
    // Lanza SessionException si el usuario no está habilitado.
    void userValidateApp(UserModel user);

    // Verifica una API key (ConsumerKey + ConsumerSecret) contra dbo.ApiKeys.
    bool auth(AuthJWTModel auth);
}
```

Implementación: `TokenService`. Golpea SQL Server vía `IDatabaseContext` (ver skill `optiplant-context`).

### 2.3 `IUserAuthJWT` — `Services/Auth/Interfaces/IUserAuthJWT.cs`

```csharp
public interface IUserAuthJWT
{
    // Orquesta la validación completa: decodifica el JWT y, si el user
    // tiene Id_app != 0, verifica acceso a la app vía ITokenService.
    // Lanza SessionException("JWT NOT CONTENT") si el token es null/vacío.
    void ValidateAppSession(string jwt);
}
```

Este es el servicio que consume `UserAuthFilter`. **No lo llamés desde un controller** — el filtro ya lo hace.

### 2.5 Los DOS flujos del pipeline — `[SkipUserAuth]` no significa "sin auth"

Optiplant.Core expone **dos modos de autenticación** según la presencia o
ausencia del atributo `[SkipUserAuth]`. Esto es **arquitectónico**, no un
flag cosmético — cada modo tiene un side-effect distinto en BD.

| Paso del pipeline HTTP                         | Endpoint **SIN** `[SkipUserAuth]` (por defecto)                                   | Endpoint **CON** `[SkipUserAuth]`                                                        |
|------------------------------------------------|-----------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------|
| `JwtBearerMiddleware` (ASP.NET)                | Valida firma + expiración contra `JWT_SECRET_KEY` si hay `[Authorize]`           | Idem — no lo afecta el atributo                                                         |
| `TrackingLoginMiddleware`                      | **Pasa directo**, no toca BD (`hasSkipUserAuth == false` → `_next(); return;`)    | **Captura body + response envelope + Authorization header** → `INSERT INTO login_tracking` con status OK/ERROR |
| `UserAuthFilter.OnActionExecuted` (post-acción)| Lee `Authorization: Bearer …` → `IUserAuthJWT.ValidateAppSession(jwt)` → decodifica claims + si `Id_app != 0` hace `SELECT ... FROM userApplication` vía `ITokenService.userValidateApp(user)` | **`return` inmediato** — no valida sesión, no toca BD                                   |
| En caso de fallo                               | Tira `SessionException("Invalid credentials.")` → status 601 envelope              | Nunca falla por auth; el request llega a la acción incluso sin JWT                      |
| Tabla BD afectada                              | `userApplication` (SELECT)                                                         | `login_tracking` (INSERT por cada request)                                              |
| Intención real                                 | **Consumidor interno** (browser app) con sesión activa ligada a `userApplication` | **Consumidor externo** (API key / cliente server-to-server / webhook) que ya se autenticó en `/Token/login` y emite llamadas auditadas |

**Citas del código:**
- `Filters/UserAuthFilter.cs:20-50` — el filter corre en `OnActionExecuted`
  (no `OnActionExecuting`), detecta el atributo por reflection con
  `ControllerTypeInfo.IsDefined(typeof(SkipUserAuthAttribute), true)` y
  hace `return` antes de validar.
- `Middlewares/TrackingLoginMiddleware.cs:36-42` — el guard está
  **invertido**: `if (!hasSkipUserAuth) { await _next(); return; }`. O sea,
  **solo los endpoints con `[SkipUserAuth]` pasan por el tracker**.
- `Middlewares/TrackingLoginMiddleware.cs:102-136` — el `InsertTrackingData`
  escribe `controller`, `method`, `verb`, `body`, `id_correlation`, `id_status`
  en la tabla `login_tracking` dentro de una transacción.
- `Services/Auth/Services/UserAuthJWT.cs:12-19` — `ValidateAppSession` hace
  `GetUserFromToken` (offline) + `userValidateApp` (SELECT) solo si
  `user.Id_app != 0`, nunca toca `login_tracking`.

**Consecuencias prácticas** que todo reviewer debe tener en la cabeza:

1. **Un endpoint marcado `[SkipUserAuth]` NO es gratis** — cada llamada
   hace una transacción + INSERT. Para un probe de Kubernetes que corre
   cada 10 segundos, eso son ~8 640 filas/día por pod en `login_tracking`.
   Cuando sea necesario un endpoint verdaderamente sin side-effects
   (health, readiness), evaluá registrar la ruta en un middleware que
   excluya `/health` del tracker o exponer la probe fuera de Kestrel.

2. **Un endpoint SIN `[SkipUserAuth]` requiere un JWT válido generado
   desde `/Token/login`** — no hay forma de consumirlo con una API key
   externa directa. Los clientes server-to-server **tienen que**:
   1. `POST /Token/login` con `ConsumerKey` + `ConsumerSecret` (tabla
      `ApiKeys`), obtener un JWT de aplicación.
   2. Llamar al endpoint protegido con ese JWT.

3. **En `Development`, `UserAuthFilter` hace short-circuit** (`_env.IsDevelopment() → return`).
   O sea: un endpoint sin `[SkipUserAuth]` parece funcionar sin token en
   local y revienta en QA/Prod. Correr siempre un smoke test con
   `ASPNETCORE_ENVIRONMENT=Production` antes de mergear.

4. **El `TrackingLoginMiddleware` NO hace short-circuit en Development**.
   Esto significa que un endpoint marcado con `[SkipUserAuth]` **también
   escribe en `login_tracking` localmente** — puede romper tests
   integrados si la tabla no existe en la BD de dev. Solución: correr
   local contra una BD de dev con el esquema completo, o mockear el
   middleware en tests.

### 2.6 `ITraceabilityTracker` — `Services/Auth/Interfaces/ITraceabilityTracker.cs`

```csharp
public interface ITraceabilityTracker
{
    void UpdateSession(UserSessionModel user);          // refresca fecha_ultima_actividad
    void CreateSession(UserSessionModel user, int App); // inserta fila en T_usuario_login
}
```

Usarlo **exclusivamente** durante el flujo de login/logout. `UserSessionModel` requiere al menos `User`, `Token`, `Navegador`.

### 2.7 `ICallerIdentity` — `Interfaces/ICallerIdentity.cs`

```csharp
public interface ICallerIdentity
{
    int? UserId { get; }          // REST: id_user del JWT de la Suite validado por "Bearer" · MCP: sub del token de SuiteAuth
    string? DisplayName { get; }  // solo MCP (name)
    CallerChannel Channel { get; } // Rest o Mcp (Optiplant.Core.Model)
    string? ClientId { get; }     // solo MCP (client_id)
}
```

Quién llama, leído una vez por petición de la identidad autenticada, nunca del header sin validar. En REST, `UserId` es el
`id_user` de la identidad autenticada de `HttpContext.User` cuyo `AuthenticationType` no es `McpBearer` (la que validó
el esquema `Bearer` de la Suite con `JWT_SECRET_KEY`); si no hay identidad autenticada, `UserId` es `null`. En un
endpoint sin `[Authorize]` (o con `[SkipUserAuth]`) un token que el esquema `Bearer` no valida (sin firma, firma ajena,
vencido, otro emisor o audiencia) da `null`. En MCP sale del token de SuiteAuth (`sub`). Es la forma de que un servicio
sepa a nombre de quién actúa sin recibirlo por parámetro, igual desde un controller que desde una tool MCP (skill
`optiplant-mcp-tools`).

---

## 3. Registration & DI

Todo ya está registrado en `OptiplantCoreExtensions.AddOptiplantCore()`. El consumidor del NuGet solo llama:

```csharp
builder.Services.AddOptiplantCore();
builder.Services.AddJwtAuthentication(); // en Extensions/AddJwtAuthentication.cs
```

Ciclos de vida:
- `IJwtService` → **Scoped** (depende de `ICorrelationIdAccessor`).
- `ITokenService` → **Scoped** (depende de `IDatabaseContextFactory`).
- `IUserAuthJWT` → **Scoped**.
- `ITraceabilityTracker` → **Scoped**.
- `ICallerIdentity` → **Scoped** (`HttpCallerIdentity`), en todos los backends, con o sin MCP.
- `UserAuthFilter` → registrado como filtro global de MVC en `AddOptiplantCore()`.

`AddJwtAuthentication()` además:
1. Hace `services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"))`.
2. Verifica `JWT_SECRET_KEY` — si falta lanza `MissingJwtSecretException`.
3. Registra `AddAuthentication().AddJwtBearer(...)` con los `TokenValidationParameters`.
4. Conecta `OnChallenge` para devolver status `601` + payload `Results<string>.Error("No autorizado", correlationId)`.

---

## 4. Usage patterns

### 4.1 Login: emitir JWT (patrón canónico)

```csharp
// ✅ CORRECTO — el controller delega todo a los servicios del framework
public class TokenController(
    ITokenService tokenService,
    IJwtService jwtService,
    ITraceabilityTracker tracker,
    IResponseBuilder response) : ControllerBase
{
    [HttpPost("login")]
    [SkipUserAuth] // login es público — el filtro no debe correr acá
    public IActionResult Login([FromBody] LoginRequest dto)
    {
        if (!tokenService.auth(new AuthJWTModel { name = dto.ApiName, api_key = dto.ApiKey }))
            throw new SessionException("API key inválida.");

        var user = tokenService.ValidarToken(dto.UserId, dto.SessionToken, dto.AppId, dto.MenuId)
                   ?? throw new SessionException("Credenciales inválidas.");

        user.jwtToken = jwtService.GenerateToken(user); // ⬅ firma el JWT

        tracker.CreateSession(
            new UserSessionModel { User = user.Usuario, Token = user.jwtToken, Navegador = Request.Headers.UserAgent },
            user.Id_app);

        return response.Ok(user, "login exitoso");
    }
}
```

### 4.2 Endpoint protegido (flujo automático)

```csharp
// ✅ Nada que hacer en el controller. UserAuthFilter ya corre en OnActionExecuted
// y llama a IUserAuthJWT.ValidateAppSession(jwt) con el Authorization header.
[HttpGet("me")]
public IActionResult Me([FromServices] IJwtService jwt)
{
    var token = Request.Headers.Authorization.ToString()["Bearer ".Length..].Trim();
    var user  = jwt.GetUserFromToken(token);
    return _response.Ok(user);
}
```

### 4.3 Endpoint "externo" / auditado con `[SkipUserAuth]`

`[SkipUserAuth]` **no** es `[AllowAnonymous]`. Úsalo solo cuando el
endpoint es consumido por un cliente externo (API key, webhook, probe de
orquestador) y querés que la llamada quede **auditada** en
`login_tracking`. Cada request marcado con este atributo hace un INSERT
transaccional en esa tabla — es un costo real.

```csharp
// ✅ Webhook de un sistema externo — audita cada llamada
[SkipUserAuth]
[HttpPost("webhook/n8n")]
public IActionResult N8nHook([FromBody] N8nPayload dto)
{
    // … procesa el webhook
    return _response.Ok("received");
}

// ✅ Probe de K8s — también audita (costo aceptado)
[SkipUserAuth]
[HttpGet("health")]
public IActionResult Health() => _response.Ok("ok");

// ✅ Login público — obligatorio [SkipUserAuth] para que el filter no
// intente validar el token que el usuario ni siquiera tiene todavía
[SkipUserAuth]
[HttpPost("login")]
public IActionResult Login(LoginRequest dto) { /* … */ }
```

**Checklist antes de marcar con `[SkipUserAuth]`:**

1. ¿El llamante es un humano usando la app web? → **NO uses el atributo**.
   Ese flujo debe pasar por `UserAuthFilter` + `userValidateApp`.
2. ¿El llamante es un sistema externo / webhook / probe? → sí.
3. ¿Aceptás que cada llamada haga un INSERT en `login_tracking`? → sí.
4. ¿La tabla `login_tracking` existe en la BD de este ambiente? → sí.
   (En dev local, hay que tenerla o el middleware tira una excepción.)
5. ¿Si es un probe de alta frecuencia, ya considerás el volumen de filas
   que genera? → ver §2.5 consecuencia 1.

### 4.4 Token server-to-server (API key)

```csharp
// ✅ CORRECTO — ruta alternativa para consumidores externos
string apiToken = _jwtService.GenerateToken(
    secret:    "nombre-del-cliente",
    keySecret: "irrelevante"); // el segundo parámetro es legacy, no se usa
```

### 4.5 Decodificar un JWT

```csharp
// ✅ CORRECTO
UserModel user = _jwtService.GetUserFromToken(jwtString);
_logger.LogDebug("Request de {UserId} corr {Corr}", user.ID_user, correlation.CorrelationId);

// ❌ INCORRECTO — nunca parsear JWT a mano con JwtSecurityTokenHandler en un controller
var handler = new JwtSecurityTokenHandler();
var claims = handler.ReadJwtToken(jwtString).Claims; // duplicación y bypass del servicio
```

---

## 5. Configuration

### 5.1 `appsettings.json`

```json
{
  "JwtSettings": {
    "Issuer":          "Optiplant.Auth",
    "Audience":        "Optiplant.Apis",
    "ExpirationUnit":  "Hours",     // "seconds" | "minutes" | cualquier otra cosa → hours
    "ExpirationValue": 8
  }
}
```

Mapea a `Security/Models/JwtSettings.cs`. Expuesto vía `IOptions<JwtSettings>`.

### 5.2 Variable de entorno (obligatoria)

```bash
JWT_SECRET_KEY=<al menos 32 caracteres, HMAC-SHA256>
```

- Leída en el constructor de `JwtService` y en `AddJwtAuthentication()`.
- Si falta → `MissingJwtSecretException` (ver §6) — la API **no arranca**.
- **Nunca** ponerla en `appsettings.json` ni hardcodearla (regla 8 de CLAUDE.md).

---

## 6. Rules

1. **R1 — Nunca instanciar `JwtService`/`TokenService` a mano.** Inyectar siempre la interfaz. El `new JwtService(...)` pierde `ICorrelationIdAccessor` y rompe la trazabilidad.
2. **R2 — El JWT se emite únicamente vía `IJwtService.GenerateToken(UserModel)`** tras haber llamado a `ITokenService.ValidarToken(...)`. No emitir tokens sin pasar antes por la validación de BD.
3. **R3 — Nunca loguear el JWT completo.** Lo permitido: `user.ID_user`, `correlationId`, `user.Rol`. **Prohibido:** el string del token, el secret, `user.jwtToken`, headers de Authorization crudos (regla 8 de CLAUDE.md).
4. **R4 — `JWT_SECRET_KEY` solo desde env var.** Si necesitás otra key (rotación), agregá un método nuevo en `IJwtService` y deprecá el viejo con `[Obsolete]` (regla 6.1 de CLAUDE.md).
5. **R5 — `[SkipUserAuth]` activa un segundo camino del pipeline, no un bypass.** Un endpoint sin el atributo corre `UserAuthFilter.ValidateAppSession` (decodificación + `userValidateApp` contra la tabla `userApplication`) y NO es auditado. Un endpoint con el atributo hace `return` en el filter y **sí** es auditado por `TrackingLoginMiddleware` con `INSERT INTO login_tracking`. No hay middle ground. Ver §2.5.
6. **R6 — En `Development`, `UserAuthFilter` hace short-circuit pero `TrackingLoginMiddleware` NO.** O sea: en local los endpoints protegidos parecen pasar sin token, pero los marcados con `[SkipUserAuth]` siguen insertando en `login_tracking`. Siempre correr un smoke test con `ASPNETCORE_ENVIRONMENT=Production` antes de mergear para detectar tokens faltantes.
7. **R7 — `ITraceabilityTracker` solo se invoca en el flujo de login.** No llamarlo en cada request para "refrescar sesión" — eso es trabajo del middleware de tracking, no de un controller.

---

## 7. Anti-patterns

```csharp
// ❌ Instanciar JwtService a mano — pierde correlation id y settings
var jwt = new JwtService(Options.Create(new JwtSettings()), null);

// ❌ Validar el JWT en el controller — duplica la lógica del filter
[HttpGet("data")]
public IActionResult Get()
{
    var token = Request.Headers["Authorization"];
    var handler = new JwtSecurityTokenHandler();
    handler.ValidateToken(token, /* params */, out _); // NO
    ...
}

// ❌ Hardcodear el secret
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("super-secreto-123"));

// ❌ Llamar GenerateToken sin pasar por ValidarToken primero
public IActionResult Login(LoginDto dto)
{
    var fakeUser = new UserModel { ID_user = dto.Id, Rol = "admin" };
    return Ok(_jwtService.GenerateToken(fakeUser)); // BYPASS DE SESIÓN
}

// ❌ Loguear el token
_logger.LogInformation("Token emitido: {Jwt}", user.jwtToken);

// ❌ Atrapar Exception en el filter/servicio de auth — solo el ExceptionHandlingMiddleware
try { _userAuthJWT.ValidateAppSession(jwt); }
catch (Exception ex) { return Unauthorized(ex.Message); } // NO — tirá SessionException
```

---

## 8. Tabla de excepciones

| Excepción | Dónde la lanza el framework | Cómo la trata `ExceptionHandlingMiddleware` |
|---|---|---|
| `MissingJwtSecretException` | Constructor de `JwtService` o `AddJwtAuthentication()` si falta `JWT_SECRET_KEY`. | La API no arranca — falla de bootstrap. |
| `JwtConfigurationException` | `AddJwtAuthentication()` si la sección `JwtSettings` no se puede bindear. | La API no arranca. |
| `SessionException` | `UserAuthFilter` cuando `ValidateAppSession` explota; `ITokenService.userValidateApp` si el user perdió acceso a la app; `IUserAuthJWT.ValidateAppSession` si el JWT está vacío. | Middleware detecta `ex.GetType().Name == "SessionException"` → status `601` + payload estándar. No manda correo de error (es un error de usuario, no de sistema). |

Ver también el skill **optiplant-exceptions** para la plantilla de creación de nuevas excepciones de Auth.

---

## 9. Checklist al tocar el código de Auth

- [ ] El servicio nuevo se inyecta vía interfaz, nunca `new`.
- [ ] Si agrego un claim nuevo en `GenerateToken(UserModel)`, también lo leo en `GetUserFromToken` (y documento el breaking change — R6.1 del CLAUDE.md).
- [ ] Si el endpoint es público, lleva `[SkipUserAuth]`.
- [ ] No estoy logueando el JWT, el secret, ni el header Authorization.
- [ ] La excepción que lanzo hereda de `AppException` (por lo general `SessionException`).
- [ ] Si toqué `JwtSettings`, actualicé los `appsettings.*.json` de todos los ambientes.
- [ ] `dotnet build` sin warnings, SonarQube limpio.

---

## 10. Related skills

- **optiplant-exceptions** — jerarquía `AppException`, `SessionException`, `MissingJwtSecretException`, `JwtConfigurationException`.
- **optiplant-context** — `ITokenService` y `ITraceabilityTracker` son consumidores típicos de `IDatabaseContextFactory`.
- **optiplant-response** — el `OnChallenge` del JwtBearer y los `SessionException` se serializan vía `Results<T>.Error(...)`, mismo envelope que usa `IResponseBuilder`.
- **optiplant-security** (R5) — reglas generales de manejo de secrets, logging y `[SkipUserAuth]`.
