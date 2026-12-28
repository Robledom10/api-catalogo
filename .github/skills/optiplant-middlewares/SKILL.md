---
name: optiplant-middlewares
description: "Use when: adding, editing or debugging a Middleware in the Optiplant.Core NuGet, understanding the HTTP pipeline order, or deciding between middleware vs filter vs service. Covers: the 6 built-in middlewares, their order inside UseOptiplantCore, why ExceptionHandlingMiddleware is the only place where catch(Exception) is allowed, correlation id propagation, and how to register a new middleware. Trigger keywords: middleware, InvokeAsync, pipeline, CorrelationId, ExceptionHandling, HttpContext, Use<Feature>, UseOptiplantCore, RequestLimit, Origin, TrackingLogin."
---

# Optiplant.Core — Middlewares Guide

Optiplant.Core owns the HTTP pipeline of every consuming API. All cross-cutting behavior (rate limiting, origin validation, correlation id, tracking, exception handling, audit, CORS) is wired from a single entry point: `app.UseOptiplantCore()`. Consumers never call `app.UseMiddleware<...>()` directly — they inherit the whole pipeline by calling `UseOptiplantCore` in `Program.cs`.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're adding a new middleware to the framework.
- You're modifying the order of the pipeline in `UseOptiplantCore`.
- You're debugging why a downstream service sees no correlation id, or why an exception reached the user without being formatted.
- You're tempted to `try/catch (Exception)` in a service or filter.

**Do NOT use this skill for:**
- MVC-action-level cross-cutting logic → see `optiplant-filters`.
- Business logic that belongs to a specific endpoint → that's a service, not a middleware.
- Per-endpoint opt-in behavior → that's an attribute + filter pair, not a middleware.

---

## 2. What's in `Middlewares/`

| File | Purpose | Depends on |
|---|---|---|
| `RequestLimitMiddleware.cs` | Token-bucket rate limit by `ip:endpoint`. Activates for `/Token/login`, for tokens carrying `apiExecution` claim, or for actions decorated with `[CustomRequestLimit]`. | `IOptions<RequestLimitOptions>`, `ICorrelationIdAccessor` (resolved per request from `HttpContext.RequestServices`). |
| `OriginMiddleware.cs` | Validates `Origin` header against `Origin:Protocols` / `Origin:Domains` / `Origin:Headers` / `Origin:Methods` from config. Handles CORS preflight (`OPTIONS`). Bypassed in `Development`. | `IConfiguration`, `IHostEnvironment`. |
| `CorrelationIdMiddleware.cs` | Reads `X-Correlation-ID` header (or generates a `Guid`), stores it in `HttpContext.Items["X-Correlation-ID"]`, and echoes it back in the response headers. | Nothing. |
| `TrackingLoginMiddleware.cs` | For endpoints **marked with `[SkipUserAuth]` that are NOT under `/Token`**, captures request body + input snapshot, buffers the response to inspect `success`, and inserts a row in `login_tracking` with `StatusTypes.OK` / `ERROR`. | `IDatabaseContextFactory` (scoped to `DefaultApi` connection), `BuildInputSnapshotAsyncHelper`, `RequestLoginBodyReaderHelper`. |
| `ExceptionHandlingMiddleware.cs` | The **only** place in the framework that `catch (Exception)`. Logs with correlation id, fires `IEmailError.SendEmail` fire-and-forget (unless the status code is 601), serializes a standard `Results<string>.Error` envelope, and — for `/Token/login` `SessionException` — triggers `ILoginAuditoryHandler.OnFailedLoginAuditory`. | `IEmailError`, `ILoginAuditoryHandler`, `ILogger`. |
| `SuccessLoginAuditoryMiddleware.cs` | For `/Token/login` responses with status `200 OK`, invokes `ILoginAuditoryHandler.OnSuccessLoginAuditory(context)`. | `ILoginAuditoryHandler`. |

All middlewares in this framework use the **convention-based** pattern (public `InvokeAsync(HttpContext)` + constructor DI). None implement `IMiddleware`. Keep that consistent — convention-based middlewares are instantiated once per application lifetime, so any scoped dependency must be resolved via `context.RequestServices.GetService<T>()` inside `InvokeAsync`, **not** injected into the constructor.

---

## 3. Pipeline order — `UseOptiplantCore`

From `Extensions/ApplicationBuilderExtensions.cs`:

```csharp
public static IApplicationBuilder UseOptiplantCore(this IApplicationBuilder app)
{
    // PATH_BASE env var + Swagger (Development only)

    app.UseMiddleware<RequestLimitMiddleware>();          // 1. Reject abusive traffic cheaply
    app.UseMiddleware<OriginMiddleware>();                // 2. Reject untrusted origins cheaply
    app.UseMiddleware<CorrelationIdMiddleware>();         // 3. Everything downstream gets a correlation id
    app.UseMiddleware<TrackingLoginMiddleware>();         // 4. Track [SkipUserAuth] actions (needs correlation id)
    app.UseMiddleware<ExceptionHandlingMiddleware>();     // 5. Catch EVERYTHING below, attach correlation id
    app.UseMiddleware<SuccessLoginAuditoryMiddleware>();  // 6. Audit /Token/login 200s (needs DI resolved per req)
    app.UseOptiplantCors();                               // 7. CORS response headers (Development only)

    return app;
}
```

### Why this exact order

1. **RequestLimit first.** If the IP is banned, we want to reject with 601 before doing any DB, log, or allocation. Rate limit uses a static `ConcurrentDictionary` so it has no downstream dependencies — safe to run first.
2. **Origin second.** Reject wrong protocols/domains before touching logs or DB. In `Development`, it short-circuits straight to `_next(context)`.
3. **CorrelationId third.** Every middleware **below** this line can read `context.Items["X-Correlation-ID"]`. Do not register anything that needs the correlation id **above** it.
4. **TrackingLogin fourth.** It writes to `login_tracking` with the correlation id, so it must come after step 3. It buffers the response into a `MemoryStream`, so it must come **before** `ExceptionHandlingMiddleware` — otherwise an exception below would bypass the buffer swap-back and leak the memory stream.
5. **ExceptionHandling fifth.** Acts as a `try/catch` wrapper around every middleware below it (and the MVC action). Because it's below the correlation id middleware, every logged exception includes the correlation id.
6. **SuccessLoginAuditory sixth.** Must run inside the exception boundary so that failures during audit are caught and emailed. Must run after the MVC action has produced its status code — which happens during `_next(context)`.
7. **CORS last.** It sets response headers and must be the last thing before the response flushes.

### Rule of thumb for new middleware position

| Your middleware... | Register it... |
|---|---|
| Rejects traffic cheaply without touching DB/logs | **Before** `CorrelationIdMiddleware`. |
| Needs the correlation id in logs/DB | **After** `CorrelationIdMiddleware`. |
| Can throw domain exceptions you want caught & emailed | **After** `ExceptionHandlingMiddleware`. |
| Buffers the response body | **Before** `ExceptionHandlingMiddleware` so the buffer swap still runs on success. |
| Inspects the MVC action result | **After** `_next(context)` (i.e. at the bottom, below exception handling). |

---

## 4. Usage patterns

### 4.1 Read the correlation id from any downstream middleware or service

```csharp
// ✅ Inside a middleware running AFTER CorrelationIdMiddleware
public async Task InvokeAsync(HttpContext context)
{
    var correlationId = context.Items["X-Correlation-ID"]?.ToString() ?? "NO-ID";
    _logger.LogInformation("Handling request {CorrelationId}", correlationId);
    await _next(context);
}

// ✅ Inside a service — use the accessor, not HttpContext directly
public class FooService(ICorrelationIdAccessor correlation)
{
    public void Do() => _log.Info(correlation.CorrelationId);
}
```

### 4.2 Add a new middleware to the framework

```csharp
// 1) Middlewares/AuditHeaderMiddleware.cs
namespace Optiplant.Core.Middlewares;

public class AuditHeaderMiddleware(RequestDelegate next, ILogger<AuditHeaderMiddleware> logger)
{
    private readonly RequestDelegate _next = next;
    private readonly ILogger<AuditHeaderMiddleware> _logger = logger;

    public async Task InvokeAsync(HttpContext context)
    {
        // Resolve scoped deps per request — DO NOT inject them in the ctor
        var auditor = context.RequestServices.GetRequiredService<IAuditService>();

        var correlationId = context.Items["X-Correlation-ID"]?.ToString();
        await auditor.MarkAsync(correlationId, context.Request.Path);

        await _next(context);
    }
}

// 2) Extensions/ApplicationBuilderExtensions.cs — pick the right position
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<AuditHeaderMiddleware>();      // needs correlation id → after CorrelationId
app.UseMiddleware<TrackingLoginMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
```

No DI registration is needed for convention-based middlewares — `app.UseMiddleware<T>` instantiates them reflectively.

### 4.3 How `ExceptionHandlingMiddleware` consumes `IEmailError`

```csharp
// ExceptionHandlingMiddleware.cs — excerpt
catch (Exception ex)
{
    string? correlationId = context.Items["X-Correlation-ID"]?.ToString();
    _logger.LogError(ex, "Excepción no controlada. CorrelationId: {CorrelationId} | Path: {Path}",
        correlationId ?? "NO-ID", context.Request.Path);

    int statusCode = ex.GetType().Name == "SessionException" ? 601 : 200;

    if (statusCode != 601)
    {
        var metadata = new RequestMetadataError { /* origin, body, params, path, correlationId */ };
        var emailError = context.RequestServices.GetService<IEmailError>();
        try { _ = emailError?.SendEmail(ex, JsonSerializer.Serialize(metadata)); }
        catch (Exception exEmail) { _logger.LogError(exEmail, "Falló el envío de correo"); }
    }

    var payload = Results<string>.Error("Error inesperado. Intenta más tarde.", correlationId);
    await context.Response.WriteAsync(JsonSerializer.Serialize(payload, /* camelCase */));
}
```

The email send is **fire-and-forget** (`_` discard + no `await`), but is wrapped in its own try/catch so a dead SMTP host cannot crash the request pipeline. `SessionException` is the only type that maps to `601` and skips the email — those are expected auth failures, not bugs.

---

## 5. Configuration

| Middleware | Config section | Options class |
|---|---|---|
| `RequestLimitMiddleware` | `RequestLimit:RequestLimit`, `RequestLimit:TimeWindowInSeconds` | `RequestLimitOptions` (bound in `AddRequestLimit`) |
| `OriginMiddleware` | `Origin:Protocols`, `Origin:Domains`, `Origin:Headers`, `Origin:Methods`, `Origin:AllowCredentials` | Read directly from `IConfiguration` (tech-debt — prefer `IOptions<T>` for new code) |
| `CorrelationIdMiddleware` | Header name `X-Correlation-ID` (constant) | None |
| `TrackingLoginMiddleware` | `Database:DefaultApi` connection string | None |
| `ExceptionHandlingMiddleware` | Uses `IEmailError` and `ILoginAuditoryHandler` — configured under `Email:` and the audit tables. | None |
| `SuccessLoginAuditoryMiddleware` | Same audit tables as above. | None |

---

## 6. Rules

1. **Only `ExceptionHandlingMiddleware` catches `Exception`.** Everywhere else, catch specific exceptions, handle them, and rethrow with `throw;` (never `throw ex;`).
2. **Convention-based pattern.** New middlewares must have `public async Task InvokeAsync(HttpContext context)` and a `RequestDelegate next` ctor parameter. Do not implement `IMiddleware` — it breaks the existing shape.
3. **No scoped deps in the ctor.** Convention-based middlewares are singletons. Resolve scoped services with `context.RequestServices.GetService<T>()` inside `InvokeAsync`.
4. **Preserve `X-Correlation-ID`.** Anything downstream of `CorrelationIdMiddleware` can read it via `context.Items["X-Correlation-ID"]`. Don't remove or mutate this key.
5. **Register through `UseOptiplantCore`.** Never call `app.UseMiddleware<Foo>()` from a consumer API. All pipeline wiring lives in `Extensions/ApplicationBuilderExtensions.cs`.
6. **Order is load-bearing.** Any change in the order in `UseOptiplantCore` must be justified in the PR description and matched against §3.
7. **No direct `HttpContext.Response` writes from services.** Response shaping goes through `IResponseBuilder` + `Results<T>`. Only middlewares are allowed to write the final response body (and only on the error path).
8. **Response buffering middlewares go above ExceptionHandling.** If you swap `context.Response.Body` for a `MemoryStream`, make sure the swap-back happens before an exception can unwind past your middleware — or register yourself above `ExceptionHandlingMiddleware`.
9. **No business logic inside a middleware.** Middlewares orchestrate; they don't parse DTOs, compute pricing, or touch domain state. If it's business, it's a service called from a controller.
10. **Public surface.** Every middleware type + its `Use<Feature>` extension is NuGet public API — renaming or removing either is a breaking change (CLAUDE.md §6.1).

---

## 7. Anti-patterns

```csharp
// ❌ Catching Exception outside ExceptionHandlingMiddleware
public class BadService
{
    public async Task DoAsync()
    {
        try { await _repo.GetAsync(); }
        catch (Exception) { /* swallow → telemetry hole */ }
    }
}

// ❌ throw ex — destroys the stack trace
catch (Exception ex) { throw ex; }

// ❌ Injecting a scoped service into a convention-based middleware ctor
public class BadMiddleware
{
    private readonly IScopedFoo _foo; // captured once at app startup → leaks first request's scope
    public BadMiddleware(RequestDelegate next, IScopedFoo foo) { _foo = foo; }
}

// ❌ Ad-hoc app.Use(...) in the consumer API, bypassing UseOptiplantCore
app.UseOptiplantCore();
app.Use(async (ctx, next) => { /* my own correlation id */ await next(); }); // duplicates/overrides framework behavior

// ❌ Writing the response body from a service
public class BadResponderService
{
    public async Task Fail(HttpContext ctx)
    {
        ctx.Response.StatusCode = 500;
        await ctx.Response.WriteAsync("oops"); // breaks IResponseBuilder contract
    }
}

// ❌ Registering a middleware that needs correlation id ABOVE CorrelationIdMiddleware
app.UseMiddleware<MyAuditMiddleware>(); // reads context.Items["X-Correlation-ID"] → always null
app.UseMiddleware<CorrelationIdMiddleware>();

// ❌ Buffering the response below ExceptionHandling (stream leaks on exception)
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<MyResponseBufferingMiddleware>();
```

---

## 8. Middleware vs Filter vs Service — quick picker

| Need | Choose |
|---|---|
| Intercept every HTTP request, including static files and non-MVC paths | **Middleware** |
| Intercept only specific MVC actions, read `[Attribute]` metadata, inspect action arguments after model binding | **Filter** (see `optiplant-filters`) |
| Reusable unit of business logic with DI and testability | **Service** (see `optiplant-di-registration`) |
| Reject traffic before routing (rate limit, origin) | **Middleware** |
| Enforce auth on MVC endpoints with opt-out via `[SkipUserAuth]` | **Filter** (`UserAuthFilter`) — note this is filter-based in Optiplant.Core, not middleware-based |
| Global exception handling | **Middleware** (`ExceptionHandlingMiddleware`) — **the only place** |

---

## 9. Checklist when adding a new middleware

- [ ] Lives in `Middlewares/<Name>Middleware.cs`, uses the convention-based pattern (`InvokeAsync(HttpContext)`).
- [ ] Constructor only takes singletons (`RequestDelegate`, `ILogger<T>`, `IOptions<T>`, `IConfiguration`). Scoped deps resolved per request via `context.RequestServices`.
- [ ] Registered in `Extensions/ApplicationBuilderExtensions.UseOptiplantCore` at the correct position with a comment explaining why.
- [ ] If it reads the correlation id → positioned after `CorrelationIdMiddleware`.
- [ ] If it can throw domain exceptions → positioned after `ExceptionHandlingMiddleware`.
- [ ] If it buffers the response → positioned above `ExceptionHandlingMiddleware`.
- [ ] Does **not** catch `Exception` (rethrow specific ones only). Delegates global handling to `ExceptionHandlingMiddleware`.
- [ ] Does **not** write to `context.Response` on the happy path — use `IResponseBuilder` from the controller.
- [ ] PR description documents pipeline-order impact and notes that the middleware type is now NuGet public API.

---

## 10. Related skills

- `optiplant-extensions` — how `UseOptiplantCore` is structured and how to add a `Use<Feature>` method.
- `optiplant-filters` — when to pick a filter instead of a middleware.
- `optiplant-exceptions` — the `AppException` hierarchy that `ExceptionHandlingMiddleware` reacts to.
- `optiplant-email` — how `IEmailError.SendEmail` is consumed from `ExceptionHandlingMiddleware`.
- `optiplant-di-registration` — scoped-into-singleton rule that motivates `RequestServices.GetService<T>()` inside middlewares.
