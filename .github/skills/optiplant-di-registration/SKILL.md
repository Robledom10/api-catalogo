---
name: optiplant-di-registration
description: "Use when: registering a new service in the Optiplant.Core NuGet, choosing a DI lifetime, wiring options, or debugging a missing service. Covers: the single-entry-point rule in OptiplantCoreExtensions, lifetime decision table, TryAdd idempotency, IOptions<T> pattern, and ordering. Trigger keywords: AddScoped, AddSingleton, AddTransient, DI, register service, OptiplantCoreExtensions, IServiceCollection, IOptions, TryAdd."
---

# Optiplant.Core — DI Registration Guide

Every service in the Optiplant.Core NuGet is registered through a **single entry point**: `OptiplantCoreExtensions.AddOptiplantCore(this IServiceCollection services)`. Consumers of the NuGet call this once in `Program.cs` and get the full framework wired. Breaking this rule means consumers lose services silently or get duplicated registrations.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're adding a new service, filter, middleware, or options class to the framework.
- You're deciding between `Singleton`, `Scoped`, or `Transient`.
- You need to expose an extension point (`Interfaces/`) that consumers can override.
- You hit a runtime `InvalidOperationException: Unable to resolve service for type ...`.

**Do NOT use this skill for:**
- DI inside consumer APIs — they only call `services.AddOptiplantCore()` and their own services.
- Registering optional features (Redis, S3, WebSocket) — they have their own `Add*` methods, not wired into `AddOptiplantCore()`.

---

## 2. Public API surface

**Entry point** — `Extensions/OptiplantCoreExtensions.cs` (lines 17–54):

```csharp
public static class OptiplantCoreExtensions
{
    public static IServiceCollection AddOptiplantCore(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
        services.AddScoped<IResponseBuilder, ResponseBuilder>();
        services.AddSingleton<IDatabaseContextFactory, DatabaseContextFactory>();
        services.AddScoped<ILoginAuditoryHandler, DbLoginAuditoryHandlerExtensions>();
        services.AddScoped<IEmailError, EmailError>();

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<ITraceabilityTracker, TraceabilityTracker>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IUserAuthJWT, UserAuthJWT>();

        services.AddControllers(options =>
        {
            options.Filters.Add<UserAuthFilter>();
            options.Filters.Add<JsonFilter>();
        });

        services.AddJwtAuthentication();
        services.AddRequestLimit();
        services.AddOptiplantCors();
        services.AddOptiplantSwagger();

        return services;
    }
}
```

**Consumer usage** in `Program.cs`:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOptiplantCore();
// Optional features — opt-in
builder.Services.AddRedisServices(builder.Configuration);
builder.Services.AddS3FileService(builder.Configuration);
builder.Services.AddOptiplantWebSocket();

var app = builder.Build();
app.UseOptiplantCore();
app.Run();
```

---

## 3. Lifetime decision table

| Lifetime | When | Examples from the framework |
|---|---|---|
| `Singleton` | Stateless, global, thread-safe. Factories. Connection multiplexers. Config readers. | `IDatabaseContextFactory`, `IConnectionMultiplexer` (Redis), `IAmazonS3`. |
| `Scoped` | Per-request state. Anything touching `HttpContext`. Anything consuming `ICorrelationIdAccessor`. Most business services. | `IResponseBuilder`, `IJwtService`, `ITokenService`, `IUserAuthJWT`, `ICorrelationIdAccessor`, `IEmailError`. |
| `Transient` | Lightweight, stateless, cheap to construct, short-lived. Rare in this framework. | Usually helpers wrapped as services — avoid unless the lifetime matters. |

### Decision flow

```
Does the service hold HttpContext data, correlation id, or per-request state?
    yes → Scoped
    no  → Is it expensive to build (connection pool, multiplexer, AWS client)?
              yes → Singleton
              no  → Scoped (default safe choice)
```

**Never inject a Scoped service into a Singleton** — it captures the first-request scope and leaks it. If you need a scoped dependency inside a singleton, inject `IServiceScopeFactory` and open a scope explicitly.

---

## 4. Usage patterns

### 4.1 Register a new framework service (standard shape)

```csharp
// 1) Interface in Services/Foo/Interfaces/IFooService.cs
public interface IFooService
{
    Task<string> DoAsync(int id, CancellationToken ct = default);
}

// 2) Implementation in Services/Foo/Services/FooService.cs
public class FooService(ILogger<FooService> logger, ICorrelationIdAccessor correlation) : IFooService
{
    public async Task<string> DoAsync(int id, CancellationToken ct = default)
    {
        logger.LogInformation("Foo {Id} correlation={CorrelationId}", id, correlation.CorrelationId);
        return await Task.FromResult("ok");
    }
}

// 3) Register inside OptiplantCoreExtensions.AddOptiplantCore()
services.TryAddScoped<IFooService, FooService>();
```

### 4.2 `IOptions<T>` with validation

```csharp
public class FooOptions
{
    [Required] public string Endpoint { get; set; } = default!;
    [Range(1, 3600)] public int TimeoutSeconds { get; set; } = 30;
}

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
```

Inside the service, read via `IOptions<T>`:

```csharp
public class FooService(IOptions<FooOptions> options) : IFooService
{
    private readonly FooOptions _options = options.Value;
}
```

### 4.3 Idempotent registration

Use `TryAdd*` so a consumer can override with their own implementation **before** calling `AddOptiplantCore`:

```csharp
// Consumer overrides first:
services.AddScoped<IResponseBuilder, CustomResponseBuilder>();
services.AddOptiplantCore(); // Our TryAddScoped will not overwrite

// Inside the framework:
services.TryAddScoped<IResponseBuilder, ResponseBuilder>();
```

### 4.4 Ordering that actually matters

```csharp
// ✅ HttpContextAccessor first — CorrelationIdAccessor depends on it
services.AddHttpContextAccessor();
services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();

// ✅ Factory before services that use it
services.AddSingleton<IDatabaseContextFactory, DatabaseContextFactory>();
services.AddScoped<ITraceabilityTracker, TraceabilityTracker>();
```

### 4.5 Opt-in features (NOT inside AddOptiplantCore)

These register **separately** because consumers may not need them and they pull transitive dependencies:

```csharp
services.AddRedisServices(configuration);      // needs Redis connection
services.AddS3FileService(configuration);      // needs AWS credentials
services.AddOptiplantWebSocket();              // only for WebSocket APIs
```

Rule: if a feature (a) requires extra infra the consumer may not have, or (b) pulls heavy transitive deps, it goes behind its own `Add<Feature>()` method, not inside `AddOptiplantCore()`.

---

## 5. Configuration

When your service needs config, **never** read `IConfiguration` from inside the service. The service receives `IOptions<T>` and the extension method does the binding:

```csharp
// ❌ Service reads IConfiguration
public class FooService(IConfiguration config)
{
    private readonly string _url = config["Foo:Url"]!;
}

// ✅ Extension binds, service consumes IOptions<T>
services.Configure<FooOptions>(config.GetSection("Foo"));
services.TryAddScoped<IFooService, FooService>();
```

This keeps services unit-testable without spinning up a `ConfigurationBuilder`.

---

## 6. Rules

1. **Single entry point.** Every new framework service MUST be registered in `OptiplantCoreExtensions.AddOptiplantCore()` or behind an `Add<Feature>()` method called from it.
2. **Depend on abstractions.** Register `IFoo` → `Foo`. Never `services.AddScoped<Foo>()` and then inject the concrete type.
3. **Pick the right lifetime.** Default to `Scoped` unless you have a concrete reason for `Singleton` (global, thread-safe, expensive) or `Transient`.
4. **Use `TryAdd*` for idempotency.** Consumers must be able to override by registering their own implementation before `AddOptiplantCore`.
5. **Order matters.** Register prerequisites first (`HttpContextAccessor` before `ICorrelationIdAccessor`).
6. **Use `IOptions<T>`** for configuration. Services never read `IConfiguration` directly (rule 6.3 of CLAUDE.md).
7. **Validate options at startup** with `.ValidateDataAnnotations().ValidateOnStart()` so misconfiguration fails fast.
8. **Opt-in for heavy features.** Redis, S3, WebSocket are separate `Add*` methods — not inside `AddOptiplantCore()`.
9. **Never inject Scoped into Singleton.** Use `IServiceScopeFactory` if you must.
10. **Never use service locator.** No `serviceProvider.GetService<IFoo>()` inside a service constructor or method. Always constructor injection.

---

## 7. Anti-patterns

```csharp
// ❌ Registering concrete type
services.AddScoped<TokenService>();
services.AddScoped<ITokenService, TokenService>(); // now we have two registrations

// ❌ Service locator inside a service
public class BadService
{
    private readonly IServiceProvider _sp;
    public void Do() { var foo = _sp.GetService<IFoo>(); }
}

// ❌ new-ing dependencies instead of injecting
public class BadService2
{
    private readonly FooService _foo = new FooService();
}

// ❌ Scoped into Singleton (captured scope)
services.AddSingleton<IBigCache, BigCache>(); // BigCache takes IDbContext (scoped) → bug

// ❌ Reading IConfiguration inside a service
public class BadService3(IConfiguration cfg) { private readonly string _x = cfg["X"]!; }

// ❌ Mutating a passed-in registration outside AddOptiplantCore
public static IServiceCollection AddFoo(this IServiceCollection s)
{
    s.Remove(s.First(d => d.ServiceType == typeof(IResponseBuilder))); // ❌ hijacks framework
    return s;
}

// ❌ BuildServiceProvider() in extensions to resolve things eagerly — it leaks a root provider
var sp = services.BuildServiceProvider();
var foo = sp.GetRequiredService<IFoo>();
```

> Note: `AddJwtAuthentication.cs` and `AddRequestLimit.cs` currently use `BuildServiceProvider()` to read `IConfiguration` at registration time. This is a known tech-debt pattern — prefer the `AddOptions<T>().Bind(configuration.GetSection(...))` form for new code and pass `IConfiguration` as a parameter.

---

## 8. Checklist when adding a new DI registration

- [ ] Interface exists in `Services/<Area>/Interfaces/` or `Interfaces/` (if globally overridable).
- [ ] Implementation exists in `Services/<Area>/Services/`.
- [ ] Registration is inside `OptiplantCoreExtensions.AddOptiplantCore()` (or behind an `Add<Feature>()` called from it).
- [ ] Lifetime matches the decision table (default `Scoped`).
- [ ] Uses `TryAdd*` so consumers can override.
- [ ] If it has config, an `*Options` class is bound via `AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`.
- [ ] Service constructor takes only abstractions (no `IConfiguration`, no `IServiceProvider`).
- [ ] No scoped dependency captured inside a singleton.
- [ ] Order: prerequisites registered first.
- [ ] The new registration is documented in the PR description as a framework surface change.

---

## 9. Related skills

- `optiplant-extensions` — how to structure the `Add<Feature>` / `Use<Feature>` file itself.
- `optiplant-folder-decision` — deciding where the new service file lives.
- `optiplant-security` — registering secret-holding services via env vars + `IOptions<T>`.
- `optiplant-context` — specific rules for `IDatabaseContextFactory` lifetime.
