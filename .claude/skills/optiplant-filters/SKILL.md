---
name: optiplant-filters
description: "Use when: adding, editing or debugging an ASP.NET MVC action filter in the Optiplant.Core NuGet, deciding filter vs middleware vs service, or wiring a new opt-in behavior via an attribute. Covers: UserAuthFilter, JsonFilter, global filter registration inside OptiplantCoreExtensions, attribute-driven short-circuit logic, and how filters consume DI. Trigger keywords: ActionFilter, IAsyncActionFilter, ActionFilterAttribute, UserAuthFilter, JsonFilter, filter vs middleware, global filter, ActionExecutingContext, ActionExecutedContext, [SkipUserAuth]."
---

# Optiplant.Core — Filters Guide

MVC action filters are the second cross-cutting layer in Optiplant.Core, sitting **inside** the middleware pipeline but **around** individual MVC actions. Unlike middlewares (which see every HTTP request), filters only run for routed MVC actions and have access to the action descriptor, model-bound arguments, and endpoint metadata — which makes them the right place for attribute-driven opt-in/opt-out behavior.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're adding a filter that should run for every (or some) MVC action.
- You need to read `[Attribute]` metadata from the action descriptor to decide behavior.
- You need the model-bound arguments or the action result — which middleware can't easily see.
- You're debugging why `UserAuthFilter` isn't rejecting a request.

**Do NOT use this skill for:**
- Logic that must run **before** routing (rate limit, origin, CORS) → that's a middleware (`optiplant-middlewares`).
- Global exception handling → that's `ExceptionHandlingMiddleware`, not an `IExceptionFilter`.
- Business logic → that's a service called from the controller.

---

## 2. What's in `Filters/`

| File | Kind | Scope | Purpose |
|---|---|---|---|
| `UserAuthFilter.cs` | `ActionFilterAttribute` → `OnActionExecuted` | Global (registered in `AddOptiplantCore`) | Validates the JWT session for every action **except** those decorated with `[SkipUserAuth]` or running under `IsDevelopment`. On failure throws `SessionException`, which `ExceptionHandlingMiddleware` formats as `601`. |
| `JsonFilter.cs` | `ActionFilterAttribute` → `OnActionExecuted` | Global | Appends `Content-Type: application/json` to every response. |

Both are **global** filters: registered once inside `OptiplantCoreExtensions.AddOptiplantCore()` via `AddControllers(o => o.Filters.Add<...>())`. Consumers of the NuGet do not register them a second time.

---

## 3. Registration — global filters

From `Extensions/OptiplantCoreExtensions.cs`:

```csharp
services.AddControllers(options =>
{
    options.Filters.Add<UserAuthFilter>();   // runs on every MVC action
    options.Filters.Add<JsonFilter>();       // runs on every MVC action
});
```

**Key points:**
- `options.Filters.Add<T>()` instantiates the filter **through DI** for each request — so `UserAuthFilter`'s constructor dependencies (`IUserAuthJWT`, `IWebHostEnvironment`) are resolved from the scoped container.
- Global filters are registered **once** by the framework. Consumer APIs inherit them automatically by calling `builder.Services.AddOptiplantCore()`.
- Consumers can still apply filters **per-controller** or **per-action** by decorating with `[ServiceFilter(typeof(Foo))]` or `[TypeFilter(typeof(Bar))]`.

---

## 4. `UserAuthFilter` in detail

```csharp
public class UserAuthFilter : ActionFilterAttribute
{
    private readonly IUserAuthJWT _userAuthJWT;
    private readonly IWebHostEnvironment _env;

    public UserAuthFilter(IUserAuthJWT userAuthJWT, IWebHostEnvironment env)
    {
        _userAuthJWT = userAuthJWT;
        _env = env;
    }

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        // 1) Bypass in Development
        if (_env.IsDevelopment()) return;

        // 2) Read [SkipUserAuth] via reflection from the action descriptor
        var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
        var hasSkipAttribute =
               descriptor?.MethodInfo.IsDefined(typeof(SkipUserAuthAttribute), true) == true
            || descriptor?.ControllerTypeInfo.IsDefined(typeof(SkipUserAuthAttribute), true) == true;
        if (hasSkipAttribute) return;

        // 3) /Token endpoints bypass JWT validation
        try
        {
            var typeRequest = context.HttpContext.Request.Path.StartsWithSegments("/Token");
            if (!typeRequest)
            {
                var authHeader = context.HttpContext.Request.Headers.Authorization.FirstOrDefault();
                var jwt = authHeader?["Bearer ".Length..].Trim();
                _userAuthJWT.ValidateAppSession(jwt);
            }
        }
        catch
        {
            throw new SessionException("Invalid credentials.");
        }
    }
}
```

**Behavioral notes:**
- Runs in `OnActionExecuted` (post-action, pre-result-execution). Throwing here short-circuits the response.
- The filter doesn't write to `HttpContext.Response` directly — it **throws `SessionException`**, which bubbles out to `ExceptionHandlingMiddleware`, which formats the 601 envelope. This is the canonical pattern: filters signal failure via exceptions, middlewares own the response format.
- `[SkipUserAuth]` is read with `MemberInfo.IsDefined(..., inherit: true)`, so it works when applied at either the method or the controller level.

---

## 5. Usage patterns

### 5.1 Skip auth on a single endpoint

```csharp
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet("ping")]
    [SkipUserAuth] // UserAuthFilter reads this and short-circuits
    public IActionResult Ping() => Ok("pong");
}
```

### 5.2 Skip auth on an entire controller

```csharp
[SkipUserAuth]
[ApiController]
[Route("api/[controller]")]
public class PublicDocsController : ControllerBase { /* all actions skip auth */ }
```

### 5.3 Create a new opt-in filter driven by a custom attribute

This is the canonical pattern for "make the consumer tag an action and get behavior X for free".

```csharp
// 1) Attributes/RequirePermissionAttribute.cs — pure marker, no logic
namespace Optiplant.Core.Attributes;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class RequirePermissionAttribute : Attribute
{
    public string Permission { get; }
    public RequirePermissionAttribute(string permission) => Permission = permission;
}

// 2) Filters/PermissionFilter.cs — consumes the attribute
namespace Optiplant.Core.Filters;

public class PermissionFilter : IAsyncActionFilter
{
    private readonly IUserAuthJWT _auth;
    public PermissionFilter(IUserAuthJWT auth) => _auth = auth;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Read metadata from the endpoint — NOT reflection on the descriptor
        var required = context.ActionDescriptor.EndpointMetadata
            .OfType<RequirePermissionAttribute>()
            .Select(a => a.Permission)
            .ToArray();

        if (required.Length == 0) { await next(); return; }

        var token = context.HttpContext.Request.Headers.Authorization
            .FirstOrDefault()?["Bearer ".Length..].Trim();

        if (!_auth.HasAllPermissions(token, required))
            throw new SessionException("Missing required permission.");

        await next(); // continue the pipeline
    }
}

// 3) Register globally inside AddOptiplantCore
services.AddControllers(options =>
{
    options.Filters.Add<UserAuthFilter>();
    options.Filters.Add<JsonFilter>();
    options.Filters.Add<PermissionFilter>();   // new
});

// 4) Consumer usage — controller side
[HttpPost("users")]
[RequirePermission("users.create")]
public IActionResult Create(...) { ... }
```

### 5.4 Reading action arguments (the thing middleware can't easily do)

```csharp
public class LogActionInputFilter : IAsyncActionFilter
{
    private readonly ILogger<LogActionInputFilter> _logger;
    public LogActionInputFilter(ILogger<LogActionInputFilter> logger) => _logger = logger;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // ✅ model-bound arguments are available here — middleware cannot see them
        var userId = context.ActionArguments.TryGetValue("userId", out var v) ? v : null;
        _logger.LogInformation("Action entered by user {UserId}", userId);
        await next();
    }
}
```

**Note:** logging the full request body from a filter is forbidden — see `optiplant-security` and `optiplant-logging`. Log identifiers, not payloads.

### 5.5 When to use `[ServiceFilter]` / `[TypeFilter]`

If a filter is **not** global, the consumer opts-in per-controller:

```csharp
[ServiceFilter(typeof(PermissionFilter))]   // picked up from DI
public class FooController : ControllerBase { }
```

`[ServiceFilter]` requires the filter to be registered in DI (`services.AddScoped<PermissionFilter>()`). `[TypeFilter]` doesn't require DI registration but still supports constructor injection through `ObjectFactory`.

---

## 6. Filter vs Middleware — decision table

| Concern | Middleware | Filter |
|---|---|---|
| Runs on non-MVC paths (static files, health probes) | ✅ | ❌ |
| Runs before routing | ✅ | ❌ |
| Sees action descriptor + `[Attribute]` metadata | ⚠️ via `context.GetEndpoint()` | ✅ native (`context.ActionDescriptor`) |
| Sees model-bound arguments | ❌ | ✅ `context.ActionArguments` |
| Sees action result before it's written | ❌ | ✅ `OnActionExecuted` / `OnResultExecuting` |
| Can short-circuit by throwing an exception caught by `ExceptionHandlingMiddleware` | ✅ | ✅ |
| Rate limiting, CORS, correlation id | ✅ ideal | ❌ too late |
| Endpoint-specific auth, role/permission checks | ⚠️ clumsy | ✅ ideal |

Rule of thumb: **if you need the action descriptor or arguments, it's a filter. If you need raw HTTP access or must reject before routing, it's a middleware.**

---

## 7. Rules

1. **Filters signal failure via exceptions.** Throw `AppException` subclasses (e.g. `SessionException`) and let `ExceptionHandlingMiddleware` format the response. Never `context.Result = new ObjectResult(...)` with an error payload — it bypasses the framework's response contract.
2. **Read metadata from `context.ActionDescriptor.EndpointMetadata`** (preferred) or via `ControllerActionDescriptor.MethodInfo.IsDefined(...)`. Both work — pick one consistently.
3. **Constructor DI is fine.** Unlike convention-based middlewares, filters registered with `options.Filters.Add<T>()` are resolved from the request scope, so scoped dependencies are safe.
4. **No body reads.** Do not read `HttpContext.Request.Body` from a filter — model binding already consumed it. If you need the body, rely on `context.ActionArguments`.
5. **No manual instantiation.** Never `new UserAuthFilter(...)`. Let DI construct it.
6. **Global filters register inside `AddOptiplantCore`.** Non-global, opt-in filters stay in `Filters/` but are applied per-endpoint via `[ServiceFilter]` / `[TypeFilter]` or a marker attribute pair.
7. **Pair filters with attributes, not hardcoded paths.** If the filter checks `Request.Path.StartsWithSegments("/admin")`, you've leaked business routing into the framework. Use an attribute instead.
8. **Public surface.** Filter types and their associated attributes are NuGet public API (CLAUDE.md §6.1). Renaming them is a breaking change.

---

## 8. Anti-patterns

```csharp
// ❌ Reading the request body from a filter
public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
{
    ctx.HttpContext.Request.EnableBuffering();
    using var reader = new StreamReader(ctx.HttpContext.Request.Body);
    var raw = await reader.ReadToEndAsync(); // ❌ body already drained by model binding
    await next();
}

// ❌ Writing the error response inline instead of throwing
public override void OnActionExecuted(ActionExecutedContext ctx)
{
    if (!IsValid())
    {
        ctx.Result = new ObjectResult("bad") { StatusCode = 400 }; // ❌ bypasses ExceptionHandlingMiddleware + IResponseBuilder
    }
}

// ❌ Hardcoding route-specific logic in a global filter
public override void OnActionExecuted(ActionExecutedContext ctx)
{
    if (ctx.HttpContext.Request.Path.StartsWithSegments("/admin/super-secret")) { /* ... */ }
}
// → use an attribute [RequireAdminRole] instead, and read it from EndpointMetadata

// ❌ Instantiating a filter manually
var f = new UserAuthFilter(/* ??? */); // DI should do this — never `new` it

// ❌ Injecting a scoped service into a Singleton filter
options.Filters.AddService<MySingletonFilter>(); // captures scope of first request if ctor takes IDbContext

// ❌ throw ex inside a filter
catch (Exception ex) { throw ex; } // kills the stack — always `throw;`

// ❌ Using an IExceptionFilter for global error handling
public class GlobalExceptionFilter : IExceptionFilter { /* ... */ } // ❌ belongs in ExceptionHandlingMiddleware
```

---

## 9. Checklist when adding a new filter

- [ ] Lives in `Filters/<Name>Filter.cs`, inherits `ActionFilterAttribute` or implements `IAsyncActionFilter`.
- [ ] Constructor takes only abstractions (interfaces). DI resolves them per request.
- [ ] Signals failure by throwing an `AppException` subclass — **never** by writing directly to `context.Result` / `context.HttpContext.Response`.
- [ ] If global → registered in `OptiplantCoreExtensions.AddOptiplantCore()` via `AddControllers(o => o.Filters.Add<T>())`.
- [ ] If opt-in → paired with a marker attribute in `Attributes/`; the consumer applies `[ServiceFilter]` / `[TypeFilter]` or decorates with the marker.
- [ ] Reads attribute metadata via `context.ActionDescriptor.EndpointMetadata` or `ControllerActionDescriptor` reflection — not by inspecting the URL.
- [ ] Does not read `HttpContext.Request.Body`.
- [ ] Does not log the request body or tokens (see `optiplant-logging`).
- [ ] PR description notes the filter type is now NuGet public API.

---

## 10. Related skills

- `optiplant-middlewares` — for pipeline-wide concerns that can't be expressed at the MVC-action level.
- `optiplant-attributes` — how to author the marker attribute a filter consumes.
- `optiplant-exceptions` — the `AppException` hierarchy that `UserAuthFilter` throws into.
- `optiplant-auth` — the `IUserAuthJWT` contract `UserAuthFilter` depends on.
- `optiplant-di-registration` — how global filters get DI at request time.
