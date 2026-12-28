---
name: optiplant-extensions
description: "Use when: adding a new Add<Feature> / Use<Feature> extension, structuring a file in Extensions/, or understanding the framework's middleware pipeline order. Covers: naming, chaining, TryAdd idempotency, the single entry point OptiplantCoreExtensions, and the UseOptiplantCore middleware pipeline. Trigger keywords: extension method, AddOptiplantCore, IServiceCollection extension, Use<Feature>, Add<Feature>, chaining, middleware pipeline, OptiplantCoreExtensions."
---

# Optiplant.Core — Extensions Guide

The `Extensions/` folder is the **public API** of the Optiplant.Core NuGet. Consumers call `services.AddOptiplantCore()` and `app.UseOptiplantCore()` — everything else is wired from there. This skill covers how to add new extension methods without breaking the chaining pattern, the single-entry-point rule, or the middleware pipeline order.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're adding a new `Add<Feature>` or `Use<Feature>` method.
- You're unsure where to put a new extension file (top-level vs per-service).
- You need to understand the middleware ordering in `UseOptiplantCore`.
- You're tempted to do "just a little logic" inside an extension method.

**Do NOT use this skill for:**
- Extensions on your own domain types — those live in `Services/<Area>/` or `Helpers/`, not `Extensions/`.
- Configuration binding logic — that's `IOptions<T>` + `AddOptions<T>().Bind(...)` (see `optiplant-di-registration`).

---

## 2. What belongs in `Extensions/`

Only `static` classes with methods using `this` on one of these framework types:

| Target type | Purpose |
|---|---|
| `IServiceCollection` | DI registration (`AddJwtAuthentication`, `AddOptiplantCors`, `AddOptiplantSwagger`). |
| `IApplicationBuilder` / `WebApplication` | Middleware wiring (`UseOptiplantCore`, `UseOptiplantCors`). |
| `WebApplicationBuilder` | Builder-level extensions (`WebApplicationBuilderExtensions`). |
| `HttpRequest` | Request utilities (`HttpRequestExtensions.GetBearerToken()`). |

If it's none of the above, it's **not** an extension — it belongs in `Services/` or `Helpers/`.

### Existing files (for reference)

| File | Purpose |
|---|---|
| `Extensions/OptiplantCoreExtensions.cs` | **Single entry point** — `AddOptiplantCore`. |
| `Extensions/ApplicationBuilderExtensions.cs` | `UseOptiplantCore` — the middleware pipeline order. |
| `Extensions/AddJwtAuthentication.cs` | `AddJwtAuthentication` — JwtBearer + `JwtSettings` binding. |
| `Extensions/AddRequestLimit.cs` | `AddRequestLimit` — binds `RequestLimitOptions`. |
| `Extensions/CorsServiceCollectionExtensions.cs` | `AddOptiplantCors` + `UseOptiplantCors`. |
| `Extensions/SwaggerServiceCollectionExtensions.cs` | `AddOptiplantSwagger`. |
| `Extensions/HttpRequestExtensions.cs` | Utility extensions on `HttpRequest`. |
| `Extensions/DbLoginAuditoryHandlerExtensions.cs` | `ILoginAuditoryHandler` default implementation. |
| `Extensions/WebApplicationBuilderExtensions.cs` | Builder-level helpers. |

---

## 3. Naming conventions

| Pattern | When |
|---|---|
| `Add<Feature>(this IServiceCollection …)` | Register DI services. `AddOptiplantFoo`, `AddJwtAuthentication`. |
| `Use<Feature>(this IApplicationBuilder …)` | Plug into the HTTP pipeline. `UseOptiplantCore`, `UseOptiplantCors`. |
| `<Type>Extensions.cs` | Utility extensions on an existing type. `HttpRequestExtensions`, `CorsServiceCollectionExtensions`. |

One file per logical feature. If you're adding Foo, create `Extensions/AddOptiplantFoo.cs` — don't dump it into `OptiplantCoreExtensions.cs`.

---

## 4. Single entry point rule

`OptiplantCoreExtensions.AddOptiplantCore()` is the **only** DI entry point consumers call. Any new framework service must either:

1. **Be registered directly inside `AddOptiplantCore()`**, or
2. **Be wrapped in a `Add<Feature>()` method invoked from inside `AddOptiplantCore()`.**

Look at the existing shape in `Extensions/OptiplantCoreExtensions.cs`:

```csharp
public static IServiceCollection AddOptiplantCore(this IServiceCollection services)
{
    services.AddHttpContextAccessor();
    services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
    services.AddScoped<IResponseBuilder, ResponseBuilder>();
    services.AddSingleton<IDatabaseContextFactory, DatabaseContextFactory>();
    // … more direct registrations …

    services.AddJwtAuthentication();   // ← wrapped feature
    services.AddRequestLimit();        // ← wrapped feature
    services.AddOptiplantCors();       // ← wrapped feature
    services.AddOptiplantSwagger();    // ← wrapped feature

    return services;
}
```

**Exception — opt-in features:** Redis (`AddRedisServices`), S3 (`AddS3FileService`), WebSocket (`AddOptiplantWebSocket`) are registered **separately** by the consumer because they pull heavy transitive deps. They live in `Services/<Area>/Extensions/`, not in top-level `Extensions/`, and are **not** called from `AddOptiplantCore`.

---

## 5. Canonical pattern — adding `AddOptiplantFoo`

```csharp
// Extensions/AddOptiplantFoo.cs
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Optiplant.Core.Services.Foo.Interfaces;
using Optiplant.Core.Services.Foo.Services;
using Optiplant.Core.Services.Foo.Models;

namespace Optiplant.Core.Extensions;

public static class FooServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Optiplant Foo service and binds FooOptions from the "Foo" config section.
    /// </summary>
    public static IServiceCollection AddOptiplantFoo(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<FooOptions>()
            .Bind(configuration.GetSection("Foo"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddScoped<IFooService, FooService>();
        return services;
    }
}
```

Then, if Foo is a **core** feature, wire it into `OptiplantCoreExtensions`:

```csharp
// Inside AddOptiplantCore(...)
services.AddOptiplantFoo(/* how do we get IConfiguration? */);
```

> ⚠️ `AddOptiplantCore()` currently takes no `IConfiguration` parameter. Existing extensions like `AddJwtAuthentication` and `AddRequestLimit` work around this with a temporary `BuildServiceProvider()` — see `Extensions/AddJwtAuthentication.cs` lines 18–20. This is known tech debt. For **new** features that need config, prefer adding an overload: `AddOptiplantCore(this IServiceCollection services, IConfiguration configuration)`, and thread `configuration` through the `Add<Feature>` calls.

If Foo is **opt-in**, do **not** wire it into `AddOptiplantCore`. The consumer calls `services.AddOptiplantFoo(builder.Configuration)` explicitly.

---

## 6. Chaining

Every extension MUST return the same type it receives so callers can chain:

```csharp
// ✅
public static IServiceCollection AddOptiplantFoo(this IServiceCollection services) { …; return services; }

// ❌ breaks chaining
public static void AddOptiplantFoo(this IServiceCollection services) { … }
```

Consumer usage then reads linearly:

```csharp
builder.Services
    .AddOptiplantCore()
    .AddRedisServices(builder.Configuration)
    .AddS3FileService(builder.Configuration);
```

---

## 7. Idempotency with `TryAdd*`

Consumers may override a framework service with their own implementation **before** calling `AddOptiplantCore()`. Use `TryAddScoped` / `TryAddSingleton` so the framework doesn't clobber:

```csharp
// Consumer code:
services.AddScoped<IResponseBuilder, MyCustomResponseBuilder>();
services.AddOptiplantCore(); // our TryAddScoped respects the earlier registration
```

```csharp
// ✅ idempotent
services.TryAddScoped<IResponseBuilder, ResponseBuilder>();

// ❌ always wins, breaks consumer overrides
services.AddScoped<IResponseBuilder, ResponseBuilder>();
```

---

## 8. Middleware pipeline — `UseOptiplantCore`

From `Extensions/ApplicationBuilderExtensions.cs`, the order is:

```csharp
public static IApplicationBuilder UseOptiplantCore(this IApplicationBuilder app)
{
    // PATH_BASE env var
    // Swagger (Development only)

    app.UseMiddleware<RequestLimitMiddleware>();         // 1. rate limit check
    app.UseMiddleware<OriginMiddleware>();               // 2. origin validation
    app.UseMiddleware<CorrelationIdMiddleware>();        // 3. correlation id ready
    app.UseMiddleware<TrackingLoginMiddleware>();        // 4. track actions
    app.UseMiddleware<ExceptionHandlingMiddleware>();    // 5. global error catch (after correlation id)
    app.UseMiddleware<SuccessLoginAuditoryMiddleware>(); // 6. audit successful logins
    app.UseOptiplantCors();                              // 7. CORS (Development)

    return app;
}
```

### Why this order

- **RequestLimit first** — reject abusive traffic cheaply before we allocate anything else.
- **Origin second** — validate source before logging or DB access.
- **CorrelationId third** — every subsequent middleware (including ExceptionHandling) relies on it.
- **TrackingLogin fourth** — starts tracing as soon as correlation id exists.
- **ExceptionHandling fifth** — catches everything downstream, already has correlation id to attach.
- **SuccessLoginAuditory sixth** — runs after the action completes successfully.
- **CORS last** — affects the response headers, independent of the core logic.

### Rules when adding a new middleware

- **If it needs a correlation id** → register it **after** `CorrelationIdMiddleware`.
- **If it can throw domain exceptions** → register it **after** `ExceptionHandlingMiddleware` in the pipeline — wait, no: `ExceptionHandlingMiddleware` wraps everything downstream of it, so register yours **after** `ExceptionHandlingMiddleware` to be caught by it.
- **If it rejects traffic cheaply** (rate limit, origin) → register it **before** correlation id.

Update `UseOptiplantCore` in-place and document the position in the PR description.

---

## 9. Rules

1. **Only framework types.** Extensions in `Extensions/` extend `IServiceCollection`, `IApplicationBuilder`, `WebApplication`, `WebApplicationBuilder`, or `HttpRequest`. Never domain types.
2. **Naming:** `Add<Feature>` for DI, `Use<Feature>` for pipeline, `<Type>Extensions.cs` for utilities.
3. **One file per feature.** Don't dump unrelated extensions into one mega-file.
4. **Chain.** Return the same type you received.
5. **Idempotent.** Use `TryAdd*` for DI registrations so consumers can override.
6. **No business logic.** Extensions wire things up; they don't parse, validate, or compute.
7. **No state.** Extension classes are `static`. No fields.
8. **No direct `appsettings.json` access.** Accept `IConfiguration` as a parameter or use `IOptions<T>` patterns. (Existing `BuildServiceProvider()` workarounds in `AddJwtAuthentication` / `AddRequestLimit` are tech debt — don't copy them for new code.)
9. **Single entry point.** Core services register from inside `AddOptiplantCore()`. Opt-in features live outside.
10. **Document pipeline position** when adding middleware — update `UseOptiplantCore` and leave a comment explaining why the position matters.
11. **Public surface.** Any new extension method is **NuGet public API** (CLAUDE.md §6.1). Renaming or removing it is a breaking change.

---

## 10. Anti-patterns

```csharp
// ❌ Extension with state — static classes have no fields
public static class BadExtensions
{
    private static int _callCount;                            // ❌
    public static IServiceCollection AddBad(this IServiceCollection s) { _callCount++; return s; }
}

// ❌ Extension that does business logic
public static IServiceCollection AddUsers(this IServiceCollection services, List<User> seed)
{
    foreach (var u in seed) Database.Insert(u);               // ❌ not wiring — doing work
    return services;
}

// ❌ Extension that reads appsettings.json directly via File.ReadAllText
public static IServiceCollection AddFoo(this IServiceCollection services)
{
    var json = File.ReadAllText("appsettings.json");          // ❌
    // ...
}

// ❌ Extension returning void (no chaining)
public static void AddFoo(this IServiceCollection services) { /* ... */ }

// ❌ Extension with AddScoped instead of TryAddScoped (clobbers consumer overrides)
services.AddScoped<IResponseBuilder, ResponseBuilder>();

// ❌ Mega-file with every feature
// Extensions/AllExtensions.cs  → AddOptiplantFoo, AddOptiplantBar, AddOptiplantBaz, UseFoo, UseBar

// ❌ Middleware registered in the wrong order
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>(); // ❌ exceptions lack correlation id

// ❌ Extension on a domain type
public static string ToDisplay(this UserModel user) => $"{user.Nombres} {user.Apellidos}"; // belongs in Helpers/Model
```

---

## 11. Checklist

- [ ] File is in `Extensions/` and targets a framework type (`IServiceCollection` / `IApplicationBuilder` / `HttpRequest`).
- [ ] Name matches `Add<Feature>` / `Use<Feature>` / `<Type>Extensions.cs`.
- [ ] Returns the same type it received (chainable).
- [ ] Uses `TryAdd*` for idempotent registration.
- [ ] No business logic, no state, no direct file I/O.
- [ ] If it needs config, it takes `IConfiguration` as a parameter (or binds via `AddOptions<T>()`).
- [ ] If it's core, it's called from inside `OptiplantCoreExtensions.AddOptiplantCore()`.
- [ ] If it's opt-in (needs extra infra), it lives in `Services/<Area>/Extensions/` and the consumer calls it explicitly.
- [ ] If it's a middleware, the position in `UseOptiplantCore` is documented and justified.
- [ ] The new method is treated as NuGet public API (no rename/remove without `[Obsolete]`).

---

## 12. Related skills

- `optiplant-di-registration` — lifetime table, `IOptions<T>` pattern, single-entry-point details.
- `optiplant-folder-decision` — when to put something in `Extensions/` vs `Services/<Area>/Extensions/`.
- `optiplant-security` — rules for extensions that wire JWT / secrets.
- `optiplant-exceptions` — how `ExceptionHandlingMiddleware` consumes the `AppException` hierarchy.
