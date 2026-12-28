---
name: optiplant-logging
description: "Use when: writing any ILogger call, adding logs to a service/filter/middleware, debugging what's safe to log, or choosing a log level in Optiplant.Core. Covers: ILogger<T> injection, structured logging with placeholders, log-level taxonomy, forbidden payloads (PII/tokens/secrets), correlation id propagation, double-logging avoidance. Trigger keywords: ILogger, logging, Console.Write, log level, structured logging, LogInformation, LogError, LogWarning, LogDebug, correlation id log, PII log, token log."
---

# Optiplant.Core — Logging Rules

Logging in `Optiplant.Core` is a **framework-level concern**: every log line the NuGet emits ends up in the consumer's log sink. This skill codifies the rules that keep those logs safe, searchable, and non-noisy. It expands rule **R4** of `optiplant-security` (which covers *what* is forbidden) with the *how* of structured logging and level selection.

---

## 1. When to use / When NOT to use

**Apply this skill when:**
- Adding an `ILogger<T>` call anywhere in `Services/`, `Filters/`, `Middlewares/`, `Extensions/`.
- Reviewing a PR that introduces logs.
- Debugging why logs are missing, duplicated, or leaking sensitive data.
- Choosing between `LogDebug`, `LogInformation`, `LogWarning`, `LogError`, `LogCritical`.

**Do NOT apply when:**
- The decision is about returning error messages to the client — that belongs to `IResponseBuilder` / `Results<T>.Error(...)` and is handled by `ExceptionHandlingMiddleware`. Logs and HTTP responses are independent.
- Writing `Console.Write*` — that is never allowed in the framework (see §6, Rule L1).

---

## 2. Public API surface / Key types

| Type | Role |
|---|---|
| `ILogger<T>` (`Microsoft.Extensions.Logging`) | The **only** approved way to emit logs. Inject it via constructor. |
| `ICorrelationIdAccessor` (`Context/Accessors/`) | Provides the current request correlation id. Inject alongside `ILogger<T>` when the log must be traceable. |
| `ExceptionHandlingMiddleware` (`Middlewares/`) | Already logs **every** unhandled exception with `_logger.LogError(ex, "Excepción no controlada. CorrelationId: {CorrelationId} | Path: {Path}", ...)`. Do **not** re-log caught exceptions that will re-throw. |

There is no framework-specific `ILoggerAdapter` or wrapper — always depend on `Microsoft.Extensions.Logging.ILogger<T>`.

---

## 3. Injection pattern

```csharp
public class EmailSender : IEmailSender
{
    private readonly ILogger<EmailSender> _logger;
    private readonly IDatabaseContext _context;

    public EmailSender(
        ILogger<EmailSender> logger,
        IDatabaseContextFactory contextFactory)
    {
        _logger = logger;
        _context = contextFactory.Create();
    }
}
```

- **Never** `new LoggerFactory()` / `new Logger<T>()` manually.
- **Never** inject the non-generic `ILogger` — always use `ILogger<T>` so the category name is the concrete class.
- **Never** use `Console.WriteLine`, `Console.Error.WriteLine`, `Trace.WriteLine` — those bypass the host's sinks, filters, and correlation.

---

## 4. Log levels — taxonomy for this framework

| Level | When to use | Example |
|---|---|---|
| `Trace` | Internal flow, extremely verbose, per-iteration detail. Off in prod. | `_logger.LogTrace("Cache lookup {Key}", key);` |
| `Debug` | Internal framework flow, diagnostic data for devs. **Default level for framework logs** (CLAUDE §6.4). | `_logger.LogDebug("Token validated for {UserId}", userId);` |
| `Information` | State changes worth auditing at a business level. | `_logger.LogInformation("User {UserId} logged in from {Origin}", userId, origin);` |
| `Warning` | Recoverable issue, retry, throttled request, missing optional config. | `_logger.LogWarning("Redis unavailable, falling back to DB for {Key}", key);` |
| `Error` | Failures that prevent completing an operation. **Already emitted by `ExceptionHandlingMiddleware` for unhandled exceptions.** | `_logger.LogError(ex, "Bulk insert failed for {Table}", table);` |
| `Critical` | Service-level failures that compromise the whole process (startup failure, corrupt state). Reserved for the framework itself. | `_logger.LogCritical(ex, "JWT secret key missing; auth pipeline cannot start");` |

**Default framework behavior:** emit at `Debug`/`Trace` to avoid polluting consumer logs. Only promote to `Information` when the event is meaningful to a consumer operator — e.g. `"User {UserId} logged in"`, `"File {Key} uploaded to S3 bucket {Bucket}"`, `"Email sent to {AccountType}"`.

---

## 5. Structured logging — the only supported form

### ✅ Placeholders (structured)

```csharp
_logger.LogInformation(
    "Login success for {UserId} origin={Origin} correlation={CorrelationId}",
    user.ID_user, origin, correlationId);

_logger.LogWarning(
    "JWT validation failed correlation={CorrelationId} errorCode={ErrorCode}",
    correlationId, "JWT_INVALID");

_logger.LogError(
    ex,
    "Bulk insert failed into {Table} rowCount={RowCount}",
    tableName, rows.Count);
```

- Placeholders become **structured properties** in Serilog / Elastic / Seq / Azure AppInsights.
- The exception is **always** the first argument of `LogError` / `LogCritical` — never `ex.ToString()` in the template.
- Property names use `PascalCase` — they become column names in the log sink.

### ❌ Interpolation / concatenation

```csharp
// ❌ loses structured fields, re-formats even if the level is filtered out
_logger.LogInformation($"User {user.ID_user} did X");

// ❌ same problem + allocates every call
_logger.LogDebug("Processing " + key + " at " + DateTime.UtcNow);

// ❌ exception passed as string — stack trace lost from structured sinks
_logger.LogError("Failed: " + ex);
_logger.LogError("Failed: {Err}", ex.ToString());

// ✅ correct
_logger.LogError(ex, "Failed processing {Key}", key);
```

---

## 6. Rules (L1–L8)

### L1 — Always inject `ILogger<T>`, never instantiate, never `Console.Write*`
Logging goes through DI. Manual loggers bypass the consumer's filter configuration and correlation scope.

### L2 — Structured logging only, never interpolation
Every log must use `{Placeholder}` syntax. String interpolation and concatenation are forbidden — even for `Debug` / `Trace`.

### L3 — Framework default level is `Debug` / `Trace`
Logs coming from `Optiplant.Core` itself must not spam consumer production logs. Promote to `Information` only for events the consumer operator cares about.

### L4 — Forbidden payloads (expands security R4)
**Never** log any of the following, at any level:
- Full or partial JWT token, `Authorization` header value.
- Raw login request body, password fields, refresh tokens.
- Connection strings (even truncated).
- AWS S3 access keys / secret keys, SMTP passwords.
- PII: full email address, phone, national id, full name when combined with other personal data.
- Cookies, session identifiers that act as credentials.

### L5 — Allowed payloads
Correlation id, integer user id, timestamps, operation name, `ErrorCode` string, row counts, durations in ms, HTTP path, status code, bucket name, table name, S3 key prefix (not signed URLs).

### L6 — Correlation id is the trace key
When a log line belongs to an HTTP request, include the correlation id:

```csharp
public class TokenService : ITokenService
{
    private readonly ILogger<TokenService> _logger;
    private readonly ICorrelationIdAccessor _correlation;

    public TokenService(ILogger<TokenService> logger, ICorrelationIdAccessor correlation)
    {
        _logger = logger;
        _correlation = correlation;
    }

    public string Issue(int userId)
    {
        _logger.LogInformation(
            "JWT issued for {UserId} correlation={CorrelationId}",
            userId, _correlation.CorrelationId);
        return _jwt.Generate(userId);
    }
}
```

Or use `BeginScope` when multiple log lines share the same request context:

```csharp
using (_logger.BeginScope(new Dictionary<string, object?>
{
    ["CorrelationId"] = _correlation.CorrelationId,
    ["UserId"] = userId
}))
{
    _logger.LogDebug("Step 1 started");
    _logger.LogDebug("Step 2 started");
}
```

### L7 — Log once, log deep
Log at the **entry** of an operation (at `Debug`) and at the **failure** point (at `Error` / `Warning`). Do not re-log the same exception at every catch level on its way up — `ExceptionHandlingMiddleware` already emits the final `LogError` for anything that reaches the top.

```csharp
// ✅ catch, add context, re-throw — do NOT log here
catch (SqlException ex)
{
    throw new AppException("DB_WRITE_FAILED", "Could not persist order", ex);
}

// ❌ double-log: the middleware will log it again
catch (SqlException ex)
{
    _logger.LogError(ex, "DB write failed");
    throw;
}
```

Log at the catch site **only** when you are swallowing the exception (and you have a very good reason to swallow it, like the `emailError?.SendEmail` best-effort call in `ExceptionHandlingMiddleware`).

### L8 — Never log inside tight loops
Loops with thousands of iterations must not log per-iteration at `Information` or higher. Use `Trace`/`Debug`, sample (`if (i % 1000 == 0)`), or aggregate after the loop.

---

## 7. Anti-patterns

```csharp
// ❌ L1: manual logger
var logger = new LoggerFactory().CreateLogger("Foo");

// ❌ L1: Console
Console.WriteLine($"User {user.Email} logged in");

// ❌ L2 + L4: interpolation + PII
_logger.LogInformation($"User {user.Email} ({user.Phone}) logged in");

// ❌ L4: token in log
_logger.LogDebug("Authorization header: {Auth}", ctx.Request.Headers.Authorization);

// ❌ L4: raw login body
var body = await reader.ReadToEndAsync();
_logger.LogDebug("Login payload: {Body}", body);

// ❌ L4: connection string
_logger.LogError("Cannot connect: {Conn}", _connectionString);

// ❌ L7: double-log on re-throw
catch (Exception ex)
{
    _logger.LogError(ex, "Something failed");
    throw;
}

// ❌ LogError without passing the exception
catch (Exception ex)
{
    _logger.LogError("Failed: {Err}", ex.ToString());
    throw;
}

// ❌ L8: per-iteration logging
foreach (var row in rows) // 100k rows
{
    _logger.LogInformation("Processing row {Id}", row.Id);
}

// ❌ Category hidden — uses non-generic ILogger
public MyService(ILogger logger) { _logger = logger; }
```

---

## 8. Checklist before committing a log line

- [ ] `ILogger<T>` injected (never `ILogger`, never `new`, never `Console.*`).
- [ ] Uses `{Placeholder}` syntax — no `$"..."` or `+`.
- [ ] For `LogError` / `LogCritical`, the exception is the **first** argument.
- [ ] Level matches the event importance (`Debug` for internal flow, `Information` for audit-worthy state changes).
- [ ] No JWT, body, password, connection string, AWS key, or PII in the template or arguments.
- [ ] Correlation id included when the log belongs to an HTTP request.
- [ ] Not duplicating a log that `ExceptionHandlingMiddleware` will already emit.
- [ ] Not emitting inside a tight loop at `Information`+.

---

## 9. Related skills

- `optiplant-security` — R4 (forbidden payloads) is the parent rule for §6-L4 here.
- `optiplant-exceptions` — how to wrap/re-throw without double-logging.
- `optiplant-context` — `ICorrelationIdAccessor` source.
- `optiplant-response` — why HTTP error responses are separate from logs.
- `optiplant-sonar` — how to write the log line so SonarQube passes it: `[LoggerMessage]` methods (CA1873) and, in a `catch`, the exception as the first argument or no log when another piece already records the event (S6667).
