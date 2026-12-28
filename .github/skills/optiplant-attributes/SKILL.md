---
name: optiplant-attributes
description: "Use when: authoring a new marker attribute, consuming an existing one from a filter/middleware/helper, or deciding whether an attribute should live in Attributes/ or next to a service. Covers: [SkipUserAuth], [CustomRequestLimit], [ColumnName], [McpToolClass], the 'attributes are pure markers' rule, AttributeTargets/AllowMultiple choices, and why attributes cannot receive DI. Trigger keywords: attribute, marker, [SkipUserAuth], [CustomRequestLimit], [ColumnName], custom attribute, Attribute class, AttributeUsage, AttributeTargets."
---

# Optiplant.Core — Attributes Guide

Attributes in Optiplant.Core are **pure markers**. They carry metadata that a filter, middleware or helper reads by reflection at runtime. They never contain logic, never touch `HttpContext`, never resolve DI. If you find yourself wanting to put a `try/catch`, a service call, or an `ILogger` inside an attribute, stop — you're building a filter or a service, not an attribute.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're adding a new `[SomethingAttribute]` that consumer APIs will decorate controllers/actions/properties with.
- You're wiring a filter or middleware that must react to an attribute.
- You're debugging why `[SkipUserAuth]` or `[CustomRequestLimit]` has no effect.

**Do NOT use this skill for:**
- ASP.NET Core built-in attributes (`[Authorize]`, `[FromBody]`, `[Route]`) — those are framework-provided, not ours.
- Cross-cutting logic that should run unconditionally → that's a filter/middleware without an attribute gate.
- Validation attributes (`[Required]`, `[Range]`) → use `System.ComponentModel.DataAnnotations`.

---

## 2. What's in `Attributes/` (and one exception)

| Attribute | Location | Targets | Consumed by | Purpose |
|---|---|---|---|---|
| `SkipUserAuthAttribute` | `Attributes/` | `Method` + `Class` | `UserAuthFilter` (`Filters/`), `TrackingLoginMiddleware` (`Middlewares/`) | Opt-out from the global JWT session validation. Also drives the tracking middleware's "is this a skippable, non-/Token action" decision. |
| `CustomRequestLimitAttribute` | `Attributes/` | `Method` + `Class` | `RequestLimitMiddleware` | Per-endpoint override for the request-limit threshold. Carries a single `int MaxRequests` payload. |
| `ColumnNameAttribute` | `Services/DataAccess/Services/DbExecutor/` | `Property` (`AllowMultiple = false`) | `DbExecutor` mapper | Maps a C# property to a non-matching SQL column name. Lives next to its consumer (see §4). |
| `McpToolClassAttribute` | `Attributes/` | `Method` (`AllowMultiple = false`, `Inherited = false`) | The MCP tool catalog (`Services/MCPService/Services/McpToolCatalog.cs`) and its audit | `[McpToolClass(McpToolClass.Read \| Write \| Destructive)]`: la clase de una tool MCP. Obligatorio en cada `[McpServerTool]`, o el backend no arranca (skill `optiplant-mcp-tools`). |

All framework attributes are **sealed** (or effectively so) and contain at most one or two read-only properties.

---

## 3. The core rule — attributes are markers

```csharp
// ✅ Correct — a pure marker
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class SkipUserAuthAttribute : Attribute { }

// ✅ Correct — a marker with metadata
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class CustomRequestLimitAttribute : Attribute
{
    public int MaxRequests { get; }
    public CustomRequestLimitAttribute(int maxRequests) => MaxRequests = maxRequests;
}
```

The attribute's only job is to say "I am here" and optionally carry a few primitive/string/enum values. The code that enforces the behavior lives in the filter, middleware, or helper that reads the attribute.

**Why the rule exists:**
- Attributes are instantiated by the runtime at **metadata-load time**, not per request. They cannot see `HttpContext`, cannot resolve DI, cannot `await`, cannot log.
- If an attribute throws in its constructor, the type that carries it fails to load — a nightmare to debug in production.
- Attributes are applied lexically at compile time. Testing a behavior that lives inside an attribute means compiling a fake consumer, not writing a unit test.

All of this means: **the code that does the work lives elsewhere**. The attribute is only a tag.

---

## 4. Where to put the attribute file

| Attribute scope | Location |
|---|---|
| Consumed by a filter/middleware in the framework, applied by consumer APIs to controllers/actions | `Attributes/` |
| Consumed by one specific service and meaningless outside it (e.g. `[ColumnName]` for `DbExecutor`) | `Services/<Area>/` next to its consumer |
| Validation on a DTO that lives in `Model/` | Use existing `System.ComponentModel.DataAnnotations` attributes — do not invent a parallel set |

Rule: if at least two framework components (e.g. a filter **and** a middleware, like `[SkipUserAuth]`) read the attribute, it goes in `Attributes/`. Otherwise, colocate it with its sole consumer.

---

## 5. How attributes are consumed

### 5.1 Reading from a filter — via `ControllerActionDescriptor` reflection

```csharp
// UserAuthFilter.cs — reads [SkipUserAuth]
var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
var hasSkipAttribute =
       descriptor?.MethodInfo.IsDefined(typeof(SkipUserAuthAttribute), true) == true
    || descriptor?.ControllerTypeInfo.IsDefined(typeof(SkipUserAuthAttribute), true) == true;
if (hasSkipAttribute) return;
```

### 5.2 Reading from a middleware — via `Endpoint.Metadata`

```csharp
// RequestLimitMiddleware.cs — reads [CustomRequestLimit]
var endpoint = context.GetEndpoint();
var customLimitAttr = endpoint?.Metadata?.GetMetadata<CustomRequestLimitAttribute>();
int effectiveRequestLimit = customLimitAttr?.MaxRequests ?? _requestLimit;
```

`Endpoint.Metadata` is populated by ASP.NET Core during routing and is the **preferred** way to read attributes from middleware — it's faster than reflection and works for minimal APIs too.

### 5.3 Reading from a helper — via `PropertyInfo` reflection

```csharp
// DbExecutor mapping — reads [ColumnName]
foreach (var prop in typeof(T).GetProperties())
{
    var columnAttr = prop.GetCustomAttribute<ColumnNameAttribute>();
    var columnName = columnAttr?.ColumnName ?? prop.Name;
    // ... bind reader[columnName] → prop
}
```

---

## 6. Authoring a new attribute — canonical pattern

Goal: a `[RequirePermission("edit-users")]` attribute consumed by a `PermissionFilter`.

```csharp
// 1) Attributes/RequirePermissionAttribute.cs
namespace Optiplant.Core.Attributes;

/// <summary>
/// Marks an action or controller as requiring a specific permission.
/// Consumed by PermissionFilter.
/// </summary>
[AttributeUsage(
    AttributeTargets.Method | AttributeTargets.Class,
    AllowMultiple = true,   // many permissions per endpoint
    Inherited    = true)]   // inherited by subclasses
public sealed class RequirePermissionAttribute : Attribute
{
    public string Permission { get; }

    public RequirePermissionAttribute(string permission)
    {
        // ❌ Do NOT throw here — it fails type loading
        // ❌ Do NOT call services — attributes are metadata-time
        Permission = permission;
    }
}

// 2) Filters/PermissionFilter.cs — the actual logic
namespace Optiplant.Core.Filters;

public class PermissionFilter : IAsyncActionFilter
{
    private readonly IUserAuthJWT _auth;
    public PermissionFilter(IUserAuthJWT auth) => _auth = auth;

    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var permissions = ctx.ActionDescriptor.EndpointMetadata
            .OfType<RequirePermissionAttribute>()
            .Select(a => a.Permission)
            .ToArray();

        if (permissions.Length == 0) { await next(); return; }

        var token = ctx.HttpContext.Request.Headers.Authorization
            .FirstOrDefault()?["Bearer ".Length..].Trim();

        if (!_auth.HasAllPermissions(token, permissions))
            throw new SessionException("Missing permission.");

        await next();
    }
}
```

Register the filter globally in `OptiplantCoreExtensions.AddOptiplantCore()` — see `optiplant-filters`.

---

## 7. `AttributeTargets`, `AllowMultiple`, `Inherited`

| Setting | Default | Pick when... |
|---|---|---|
| `AttributeTargets.Method` | explicit | Only actions carry the marker. |
| `\| AttributeTargets.Class` | explicit | Controllers can opt the whole class in. |
| `AttributeTargets.Property` | explicit | Per-property metadata (e.g. `[ColumnName]`). |
| `AllowMultiple = true` | `false` | The marker accumulates (e.g. many permissions). |
| `AllowMultiple = false` | ✅ default | Only one per target (e.g. one max-requests limit). |
| `Inherited = true` | ✅ default | Subclasses inherit the marker. |
| `Inherited = false` | — | Abstract base controllers shouldn't leak behavior to unrelated children. |

**Don't over-scope.** If the marker only makes sense on methods, target only methods. Overly broad `AttributeTargets` confuse consumers.

---

## 8. Rules

1. **Attributes are markers.** No logic in the constructor, no logic in properties, no method bodies except trivial getters.
2. **No DI in attributes.** You cannot inject services into an attribute's constructor. If your filter needs services, use `[ServiceFilter]` / `[TypeFilter]` on the filter itself — not on the marker attribute.
3. **No `HttpContext`.** Attributes are instantiated at metadata-load time, long before any request exists.
4. **Sealed by default.** Attributes should be `sealed` unless you have a concrete inheritance use case.
5. **Target precisely.** Pick the narrowest `AttributeTargets` that still works.
6. **Immutable payload.** Properties are `get`-only; set through the constructor.
7. **Primitive payload only.** `string`, `int`, `bool`, `enum`, `Type`, or arrays of those. The C# spec forbids most reference types in attribute arguments anyway.
8. **Name ends in `Attribute`.** The compiler allows you to drop the suffix at the call site: `[RequirePermission("x")]`.
9. **Public surface.** Every attribute in `Attributes/` is NuGet public API. Renaming, resealing, or changing its constructor signature is a breaking change (CLAUDE.md §6.1).
10. **Colocate attributes with their exclusive consumer** (e.g. `[ColumnName]` lives next to `DbExecutor`), and put shared markers in `Attributes/`.

---

## 9. Anti-patterns

```csharp
// ❌ Logic in the constructor — throws at type-load time
public sealed class BadAttribute : Attribute
{
    public BadAttribute(string url)
    {
        var result = new HttpClient().GetAsync(url).Result; // ❌ I/O + deadlock
        if (result.StatusCode != HttpStatusCode.OK)
            throw new InvalidOperationException("URL unreachable"); // ❌ crashes consumer at load
    }
}

// ❌ Attribute accessing HttpContext
public sealed class BadCurrentUserAttribute : Attribute
{
    private readonly HttpContext _ctx; // ❌ attributes have no concept of a current request
    public BadCurrentUserAttribute(HttpContext ctx) => _ctx = ctx;
}

// ❌ Service-injected constructor — not supported on plain attributes
public sealed class BadInjectedAttribute : Attribute
{
    public BadInjectedAttribute(IJwtService jwt) { /* ❌ won't work */ }
}

// ❌ Method on an attribute doing real work
public sealed class BadExecAttribute : Attribute
{
    public bool Check(string token)
    {
        return _someStaticCache.Validate(token); // ❌ logic belongs in a filter
    }
}

// ❌ Mutable attribute state
public sealed class BadMutableAttribute : Attribute
{
    public int CallCount { get; set; } // ❌ attributes are singletons per target — not a counter
}

// ❌ Over-scoped targets
[AttributeUsage(AttributeTargets.All)] // ❌ meaningless — clarify the intent
public sealed class BadBroadAttribute : Attribute { }
```

---

## 10. Checklist when authoring a new attribute

- [ ] Lives in `Attributes/` (or colocated with its exclusive consumer under `Services/<Area>/`).
- [ ] `[AttributeUsage(...)]` uses the narrowest `AttributeTargets` that still works.
- [ ] `AllowMultiple` explicitly set if more than one instance is meaningful.
- [ ] Class is `sealed`.
- [ ] Constructor has no logic — only parameter-to-property assignments.
- [ ] Properties are `get`-only.
- [ ] Payload is primitive/`string`/`enum`/`Type` only.
- [ ] The consuming filter/middleware/helper is documented or implemented in the same PR.
- [ ] Reflection lookup uses `Endpoint.Metadata.GetMetadata<T>()` (preferred) or `MemberInfo.IsDefined(..., inherit: true)`.
- [ ] No DI injected into the attribute. If DI is needed, refactor the consumer as a filter and register it with `options.Filters.Add<Filter>()` or `[ServiceFilter]`.
- [ ] PR description marks the new attribute as NuGet public API.

---

## 11. Related skills

- `optiplant-filters` — the canonical consumer of a marker attribute; shows the `[RequirePermission]` pattern end-to-end.
- `optiplant-middlewares` — how a middleware reads an attribute via `Endpoint.Metadata`.
- `optiplant-helpers` — how `DbExecutor` reads `[ColumnName]` during mapping.
- `optiplant-folder-decision` — when a new marker goes in `Attributes/` vs next to its consumer.
