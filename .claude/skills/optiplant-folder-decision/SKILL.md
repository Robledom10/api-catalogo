---
name: optiplant-folder-decision
description: "Use when: creating a new file in the Optiplant.Core NuGet and unsure which folder it belongs in. Covers: the decision tree from CLAUDE.md §2.1, a 20-row 'I'm creating X → put it in Y' table, heuristics for ambiguous cases, and the pre-create checklist. Trigger keywords: where does this go, folder, structure, new class, new file, Helpers vs Services, Filters vs Middlewares, Attributes, Model, Extensions."
---

# Optiplant.Core — Folder Decision Guide

Optiplant.Core is a NuGet library with a strict folder layout. Every new file must land in the right bucket — the folder determines how the type is registered, versioned, and consumed. This skill is the fast path for "where does my new file go?" and expands on §2.1 of CLAUDE.md.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're about to `new` a class and you don't know which `Optiplant.Core/<folder>/` it belongs to.
- You're tempted to create a new top-level folder.
- You're weighing `Helpers/` vs `Services/`, or `Filters/` vs `Middlewares/`, or `Interfaces/` vs `Services/<Area>/Interfaces/`.

**Do NOT use this skill for:**
- Renaming existing files (that's a breaking-change question — see CLAUDE.md §6.1).
- Files outside the NuGet (consumer APIs have their own layout).

---

## 2. Folder map (at a glance)

| Folder | What lives here |
|---|---|
| `Attributes/` | Marker attributes decorating consumer code (`[SkipUserAuth]`, `[CustomRequestLimit]`). |
| `Context/` | Database access — engines, factories, providers, accessors, interfaces, base class. |
| `Exceptions/` | Domain exceptions under `AppException`. Subfoldered by category (`Auth/`, `Base/`). |
| `Extensions/` | `static` classes with `this` methods on `IServiceCollection`, `WebApplication`, etc. |
| `Filters/` | ASP.NET Core MVC action/result/exception filters. |
| `Helpers/` | Pure static utilities with no state and no DI dependencies. |
| `Interfaces/` | Global extension-point contracts consumers may implement. |
| `Middlewares/` | HTTP pipeline middleware (`InvokeAsync(HttpContext, RequestDelegate)`). |
| `Model/` | DTOs, POCOs, enums shared across framework layers or exposed to consumers. |
| `Security/` | Low-level JWT/crypto logic consumed by `JwtService`. |
| `Services/<Area>/` | Anything with state, DI lifetime, and an `IFoo` + `Foo` pair. |

---

## 3. Decision tree

```
What are you creating?
│
├── A marker attribute on a controller/action/class?
│   └── → Attributes/
│
├── A domain exception (must inherit AppException)?
│   └── → Exceptions/<Category>/      (see skill optiplant-exceptions)
│
├── Something that touches a database connection?
│   ├── Engine implementation (SqlServer/PostgreSql)     → Context/Engines/
│   ├── Factory / provider resolver                      → Context/Factories or Context/Providers
│   ├── HttpContext accessor (CorrelationId etc.)        → Context/Accessors/
│   ├── Public contract                                  → Context/Interfaces/
│   ├── Abstract base class                              → Context/Base/
│   └── ADO.NET helpers (DbExecutor, BulkOps, DataHelpers) → Services/DataAccess/
│
├── A static class with `this` method on IServiceCollection / WebApplication / IApplicationBuilder / HttpRequest?
│   └── → Extensions/                 (see skill optiplant-extensions)
│
├── An ASP.NET MVC filter (IActionFilter, IAsyncActionFilter, ActionFilterAttribute)?
│   └── → Filters/
│
├── A class with `InvokeAsync(HttpContext, RequestDelegate)` or `IMiddleware`?
│   └── → Middlewares/
│
├── A service with DI lifetime, state, or ILogger / IConfiguration dependencies?
│   └── → Services/<Area>/            (Auth, Email, Redis, Response, S3Service, WebSocket, DataAccess…)
│
├── A static class with pure, stateless, DI-free methods?
│   └── → Helpers/                    (file name ends in *Helper.cs)
│
├── A DTO/POCO/enum shared across framework layers or exposed to consumers?
│   └── → Model/
│
├── A global extension-point interface consumers may implement?
│   └── → Interfaces/
│
├── Low-level JWT signing/validation primitives?
│   └── → Security/
│
└── None of the above → STOP. Discuss with the team before creating a new folder.
```

---

## 4. "I'm creating X → put it in Y"

| I'm creating | Put it in | Note |
|---|---|---|
| `[AuditAction]` marker read by a filter | `Attributes/AuditActionAttribute.cs` | Marker only, no logic. |
| `HashHelper` with SHA-256 static method | `Helpers/HashHelper.cs` | Pure, no DI. |
| `RetryHelper.RunWithRetryAsync(...)` | `Helpers/RetryHelper.cs` | Pure. |
| New JWT validation filter reading `Authorization` header | `Filters/JwtValidationFilter.cs` | Per-action auth. |
| Global request/response logger | `Middlewares/RequestLoggingMiddleware.cs` | Per-HTTP-request pipeline. |
| `ICustomMetricsSink` consumers implement | `Interfaces/ICustomMetricsSink.cs` | Extension point. |
| `IJwtService` + `JwtService` | `Services/Auth/Interfaces/IJwtService.cs` + `Services/Auth/Services/JwtService.cs` | Not in top-level `Interfaces/` — single-area contract. |
| `UserSessionModel` shared DTO | `Services/Auth/Model/UserSessionModel.cs` | If service-internal. |
| `StatusTypes` enum returned by `IResponseBuilder` | `Model/StatusTypes.cs` | Cross-layer / public. |
| `RequestJWT` POCO from decoded token | `Model/RequestJWT.cs` | Cross-layer / public. |
| `AddOptiplantFoo(IServiceCollection)` | `Extensions/AddOptiplantFoo.cs` | One file per feature. |
| `UseOptiplantFoo(IApplicationBuilder)` | `Extensions/ApplicationBuilderExtensions.cs` or `Extensions/AddOptiplantFoo.cs` | Beside the `Add` method. |
| `HttpRequestExtensions.GetBearerToken()` | `Extensions/HttpRequestExtensions.cs` | Existing utility extensions file. |
| `IEmailSender` + `SmtpEmailSender` | `Services/Email/Interfaces/` + `Services/Email/Engines/` | Mirrors existing layout. |
| `S3Options` class bound via `IOptions<T>` | `Services/S3Service/Dto/S3Options.cs` | Beside the service it configures. |
| `DtoMappingException` for DataAccess | `Services/DataAccess/Exceptions/DtoMappingException.cs` | Service-local exception. |
| New framework-level domain error | `Exceptions/<Category>/MyException.cs` | Inherits `AppException`. |
| `SqlServerContext` engine override | `Context/Engines/SqlServerContext.cs` | Per-engine. |
| `DatabaseProviderResolver` | `Context/Providers/DatabaseProviderResolver.cs` | Matches existing. |
| `IResponseBuilder` consumers might override | `Services/Response/IResponseBuilder.cs` | Already service-local; keep it there. |
| Wrapper around `ILogger` | **Nowhere — do NOT create.** | The framework uses `ILogger<T>` directly (rule 6.4). |
| Class reading `appsettings.json` directly | **Nowhere — refactor.** | Use `IOptions<T>` (rule 6.3). |
| Static class with a `HttpClient` field | **Refactor to a `Services/` class.** | It has state/dependencies. |

---

## 5. Heuristics for ambiguous cases

### 5.1 Helper vs Service

> **Question:** can I unit-test this method without spinning up a `ServiceProvider`?

- **Yes** → `Helpers/<Name>Helper.cs`. No `ILogger`, no `IConfiguration`, no `HttpClient`.
- **No** → `Services/<Area>/` with an interface and DI registration.

Example: a function that turns a `byte[]` into a base64 hash is a helper. A function that logs the hash is a service.

### 5.2 Filter vs Middleware

> **Question:** do I need `ActionExecutingContext` / `ActionExecutedContext`, or just `HttpContext`?

- **Action context** (controller, method metadata, model binding results) → `Filters/`.
- **Raw HttpContext** (everything, including static files, minimal APIs, 404s) → `Middlewares/`.

If you'd want the code to run **before routing**, it's a middleware. If it only makes sense after MVC picked an action, it's a filter.

### 5.3 Interface in `Interfaces/` vs `Services/<Area>/Interfaces/`

> **Question:** is this contract a consumer extension point, or an internal seam?

- **Consumer extension point** (consumer provides their own implementation via DI) → `Interfaces/`. Example: `ILoginAuditoryHandler`.
- **Single-implementation service seam** (only the framework implements it, consumers just depend on it) → `Services/<Area>/Interfaces/`. Example: `IJwtService`, `ITokenService`.

Move the interface up to `Interfaces/` **only** when you actually expose the extension point.

### 5.4 `Model/` vs `Services/<Area>/Models/`

> **Question:** does this type flow across multiple framework layers, or is it an implementation detail of one service?

- **Cross-layer or exposed to the consumer** → `Model/`. Renaming is a breaking change.
- **Internal to one service** → `Services/<Area>/Models/`. Free to refactor.

### 5.5 `Extensions/` vs `Services/<Area>/Extensions/`

Service-specific `Add*` methods (e.g. `S3ServiceExtensions.cs`, `WebSocketServiceExtensions.cs`) live inside `Services/<Area>/Extensions/`. Cross-cutting framework extensions (`AddJwtAuthentication`, `AddRequestLimit`, `AddOptiplantCors`) live in top-level `Extensions/`. Rule of thumb: if the extension only makes sense alongside a specific service, keep it beside the service.

### 5.6 Attribute alone vs Attribute + Filter

> **Question:** does the attribute have behavior, or does it mark code for something else?

- **Pure marker** (just a class with `: Attribute`) → `Attributes/`. The logic lives in a filter or middleware that reads it by reflection.
- **Self-contained action filter** (inherits `ActionFilterAttribute` and overrides `OnActionExecuted`) → `Filters/`. It's a filter that *happens* to be applied as an attribute.

`UserAuthFilter` is the canonical filter. `SkipUserAuthAttribute` is the canonical marker. They are in different folders because they have different responsibilities.

---

## 6. Before you create the file (checklist)

- [ ] I walked the decision tree top-to-bottom and picked the **first** matching branch.
- [ ] The file name ends in a suffix consistent with the folder (`*Helper.cs`, `*Filter.cs`, `*Middleware.cs`, `*Service.cs`, `*Exception.cs`, `*Options.cs`, `*Attribute.cs`).
- [ ] One public type per file, same name as the file (rule 5.1 of CLAUDE.md).
- [ ] If the type is public, I've read §6.1 of CLAUDE.md — this is **NuGet surface** now.
- [ ] If it needs DI, I've added the registration in `OptiplantCoreExtensions.AddOptiplantCore()` (or behind an `Add<Feature>()` called from it). See skill `optiplant-di-registration`.
- [ ] I searched the target folder first to confirm I'm not duplicating existing functionality.

---

## 7. When NOT to create a new top-level folder

The folder layout is **frozen** by convention. Adding a new top-level folder (e.g. `Caching/`, `Metrics/`, `Validation/`) forces every consumer PR to learn the new layout and bumps NuGet surface area. Before creating one:

1. **Stop.** Discuss with the team in a ticket or design PR.
2. **Exhaust existing folders.** 9 times out of 10 the concept fits in `Services/<NewArea>/`, not a new top-level folder.
3. **Document the split.** If the team approves, update CLAUDE.md §2 and §2.1 **in the same PR**.
4. **Update this skill.** Add the new folder to §2 and §3 so future decisions are fast.

If you're about to create `Optiplant.Core/Validation/`, ask first: could it be `Services/Validation/`? Almost always yes.

---

## 8. Anti-patterns

- ❌ Creating `Utils/`, `Common/`, or `Shared/` — those are symptoms of indecision. Use `Helpers/` (pure) or `Services/<Area>/` (stateful).
- ❌ Putting an interface in `Interfaces/` that only the framework implements. Keep it beside the service.
- ❌ Putting a DTO in `Model/` when it's an internal implementation detail of one service. That freezes it into the public API.
- ❌ Writing a `Middlewares/UserAuthMiddleware.cs` when the logic is action-specific — it's a filter, not a middleware.
- ❌ Writing a `Helpers/EmailHelper.cs` that instantiates an `SmtpClient`. It's a service, not a helper — it has state and I/O.
- ❌ Creating a new file in `Extensions/` that holds business logic. Extensions only wire DI and middleware.

---

## 9. Checklist

- [ ] Folder picked via §3 decision tree.
- [ ] File name matches the type name and the folder's naming suffix.
- [ ] One public type per file.
- [ ] If DI-bound, registered in `OptiplantCoreExtensions`.
- [ ] If public, treated as NuGet surface (§6.1).
- [ ] No duplication of existing code in the same folder.
- [ ] No new top-level folder without prior team discussion.

---

## 10. Related skills

- `optiplant-di-registration` — once you know the folder, how to wire DI.
- `optiplant-extensions` — rules specific to `Extensions/`.
- `optiplant-exceptions` — rules specific to `Exceptions/`.
- `optiplant-helpers` — the DataAccess helpers in `Services/DataAccess/`.
- `optiplant-context` — rules specific to `Context/`.
