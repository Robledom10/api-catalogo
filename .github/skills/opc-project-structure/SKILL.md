---
name: opc-project-structure
description: "Use when: creating any new file in an semillero_catalogo_api project (a consumer of Optiplant.Core), deciding where a controller/service/DTO belongs, or reviewing a PR that adds files. Covers: the feature-based layout, the Features/<Name>/ slice contract, why there are NO top-level Controllers/Services/Interfaces folders, the mandatory README.md per feature, and the 6-step recipe for adding a feature. Trigger keywords: feature, folder, structure, where does this go, new controller, new service, Features folder, Shared folder, DependencyInjectionConfig, AddCustomServices, slice, vertical slice."
---

# semillero_catalogo_api — Project structure (feature-based)

This skill is the **source of truth** for where new files go in any
project scaffolded from `dotnet new opc`. It applies to **consumers** of
Optiplant.Core, not to the framework itself (for framework layout see
`optiplant-folder-decision`).

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're creating a new controller, service, interface, DTO or extension
  in an semillero_catalogo_api project.
- You're about to drop a file in `Controllers/`, `Services/` or
  `Interfaces/` — **STOP**, those folders do not exist in this project.
- You're reviewing a PR and something lives outside `Features/<Name>/`.

**Do NOT use this skill for:**
- Adding files inside the `Optiplant.Core` NuGet itself (use
  `optiplant-folder-decision`).
- Deciding between framework abstractions (use the matching
  `optiplant-*` skill for the concern).

---

## 2. The golden rule

> **One feature = one folder under `Features/`. The folder is the unit of
> ownership.** Everything a controller needs to exist ships in the same
> folder: the controller itself, its service interface, its
> implementation, its DI extension, its DTOs and its README.

No shared `Controllers/`, no shared `Services/`, no shared `Interfaces/`,
no shared `Dtos/`. If two features share a DTO, the duplication is
cheaper than the coupling. If they share a service, that service is
wrong — split it.

---

## 3. The slice contract

Every feature folder must contain the **six category subfolders** plus a
DI extension file at the root plus a README. This is the canonical shape
— use it even when some subfolders would start empty:

```
Features/<Name>/
├── Controllers/
│   └── <Name>Controller.cs       [Authorize] by default
├── Services/
│   └── <Name>Service.cs          sealed implementation
├── Interfaces/
│   └── I<Name>Service.cs         service contract
├── Dtos/
│   └── <Something>.cs            public HTTP payloads (records)
├── Models/
│   └── <Something>.cs            internal-only POCOs (never leaves the feature)
├── Exceptions/
│   └── <Name>SomeException.cs    domain errors derived from AppException
├── <Name>Extensions.cs           public static IServiceCollection Add<Name>Feature(...)
└── README.md                     API contract, curl example, error codes
```

**Why the subfolders exist even when tiny.** Consistency beats terseness:
a reviewer should know exactly where every type lives in every feature,
without reading the file. If a feature has no custom models yet, the
`Models/` folder is still there so the next contributor does not debate
where to put the first one.

**The two files at the feature root (`<Name>Extensions.cs` + `README.md`)
are not a category** — they are the feature's "front door":
- `<Name>Extensions.cs` is the DI entry point (infrastructure, not domain).
- `README.md` is per-feature documentation.

Optional subfolders allowed **in addition** to the six above:
- `Queries/` — raw SQL strings or query builders, when the service grows.
- `Mappers/` — pure mapping helpers between DTOs and domain types.
- `Handlers/` — MediatR-style handlers if the feature needs them.

**Everything must remain private to the feature.** If something needs to
be shared, move it to `Shared/` and justify it in the PR description.

## 3.1 Namespace convention

Match the namespace to the folder path:

```csharp
// Features/Diagnostico/Controllers/DiagnosticoController.cs
namespace semillero_catalogo_api.Features.Diagnostico.Controllers;

// Features/Diagnostico/Services/DiagnosticoService.cs
namespace semillero_catalogo_api.Features.Diagnostico.Services;

// Features/Diagnostico/Interfaces/IDiagnosticoService.cs
namespace semillero_catalogo_api.Features.Diagnostico.Interfaces;

// Features/Diagnostico/Dtos/DiagnosticoResponse.cs
namespace semillero_catalogo_api.Features.Diagnostico.Dtos;

// Features/Diagnostico/Models/DatabaseDiagnosticInfo.cs
namespace semillero_catalogo_api.Features.Diagnostico.Models;

// Features/Diagnostico/Exceptions/DiagnosticoQueryException.cs
namespace semillero_catalogo_api.Features.Diagnostico.Exceptions;

// Features/Diagnostico/DiagnosticoExtensions.cs
namespace semillero_catalogo_api.Features.Diagnostico;  // root, no subfolder segment
```

This means the controller has a few `using` statements — that is correct
and intentional. Do **not** flatten all types into a single namespace per
feature.

---

## 4. Shared/

`Shared/` is the **only** top-level folder besides `Features/` where
domain code can live. Today it holds exactly one file:

```
Shared/
└── DependencyInjectionConfig.cs   AddCustomServices() — aggregates features
```

Acceptable additions:
- `Shared/Constants.cs` — truly cross-cutting constants.
- `Shared/Options/<Name>Options.cs` — `IOptions<T>` POCOs for cross-cutting
  config sections.
- `Shared/Middleware/<Name>Middleware.cs` — project-wide middleware (rare;
  most middleware belongs in the framework).

**Not** acceptable: generic `Helpers`, `Utils`, `Common`, `BaseService`,
`BaseController`. These are code smells — resist them.

---

## 5. DI wiring — strict per-feature rule

Each feature exposes exactly **one** public static method:

```csharp
// Features/Diagnostico/DiagnosticoExtensions.cs
public static class DiagnosticoExtensions
{
    public static IServiceCollection AddDiagnosticoFeature(this IServiceCollection services)
    {
        services.AddScoped<IDiagnosticoService, DiagnosticoService>();
        return services;
    }
}
```

`Shared/DependencyInjectionConfig.cs` aggregates them — nothing else:

```csharp
public static IServiceCollection AddCustomServices(this IServiceCollection services)
{
    services.AddHealthFeature();
    services.AddDiagnosticoFeature();
    return services;
}
```

**Never** call `services.AddScoped<IFoo, Foo>()` directly from
`AddCustomServices()`. Always through the feature's own extension method.
This makes features copy-pastable and reviewable in isolation.

---

## 6. "I'm creating X" cheat sheet

| I'm creating… | It goes in… | Notes |
|---|---|---|
| New HTTP endpoint (CRUD, query, command) | `Features/<Name>/Controllers/<Name>Controller.cs` | `[Authorize]` default. Primary-constructor injection. |
| Service that implements the feature's business logic | `Features/<Name>/Services/<Name>Service.cs` | `sealed class`, one per interface |
| Service contract | `Features/<Name>/Interfaces/I<Name>Service.cs` | Never in a top-level `Interfaces/` |
| Request / response DTO for an endpoint | `Features/<Name>/Dtos/<Name>Request.cs` or `<Name>Response.cs` | Use `record`, one type per file |
| Internal POCO only the service uses | `Features/<Name>/Models/<Poco>.cs` | Never exposed over HTTP |
| Domain exception derived from `AppException` | `Features/<Name>/Exceptions/<Name>SomeException.cs` | Constant `Code`, one file per exception |
| SQL string used by one service | `Features/<Name>/Queries/<Name>Query.cs` | Parameterised. No concatenation. |
| DI registration for the feature | `Features/<Name>/<Name>Extensions.cs` | One `Add<Name>Feature()` method, **feature root** |
| Per-feature docs (API contract) | `Features/<Name>/README.md` | Mandatory before merge, **feature root** |
| Cross-feature option POCO | `Shared/Options/<Name>Options.cs` | `IOptions<T>` binding |
| Shared constant used in ≥2 features | `Shared/Constants.cs` | Justify it in the PR |
| `bitbucket-pipelines.yml`, `Dockerfile`, `.env.sample` | Repository root | Not inside `Features/` |
| Docs that cover the whole project | `docs/` | `OVERVIEW.md`, `GUIDE.md`, `CONFIGURATION.md` |
| **Helper / Util / Common class** | ❌ STOP — refactor instead | Do not create a dumping ground |

---

## 7. Recipe — add a new feature in 6 steps

1. **Copy** `Features/Diagnostico/` into `Features/<Name>/`. It is the
   canonical `[Authorize]` + database example.
2. **Rename** every identifier from `Diagnostico*` to `<Name>*` (folder,
   files, classes, namespaces, tests).
3. **Replace** the SQL / business logic with the real implementation.
   Use `IDatabaseContextFactory` for DB access, parameterised queries,
   `DbCommand.Parameters.Add(...)`. Read `optiplant-context` and
   `optiplant-security` first.
4. **Rewrite** the feature's `README.md` for the new contract: curl
   example, response JSON, error codes.
5. **Register** the feature in `Shared/DependencyInjectionConfig.cs`:
   `services.Add<Name>Feature();`.
6. **If the feature consumes a framework capability** not yet wired
   (S3, Redis, WebSocket, Email, an extra DB connection):
   - Call the matching `AddX()` in the feature's own `<Name>Extensions.cs`,
     or (if it's truly project-wide) in `Shared/DependencyInjectionConfig.cs`.
   - Add the corresponding section to `appsettings.json` **in the same commit**.
     See `opc-appsettings`.

---

## 8. Anti-patterns to call out in code review

- **Top-level** `Controllers/` or `Services/` folder at project root → reject.
- A feature folder with files dumped at the root instead of inside the
  `Controllers/ Services/ Interfaces/ Dtos/ Models/ Exceptions/` subfolders → reject.
- A DTO living at `Features/<Name>/<Thing>Dto.cs` instead of
  `Features/<Name>/Dtos/<Thing>Dto.cs` → reject.
- A namespace that does not match the folder path (e.g. a service in
  `Features/X/Services/` declaring `namespace semillero_catalogo_api.Features.X;`) → reject.
- `BaseController` / `BaseService` / `HelpersService` → reject.
- DTO shared across two unrelated features via `Shared/Dtos/` → reject,
  duplicate instead.
- `services.AddScoped<I, T>()` inside `AddCustomServices()` without going
  through a feature extension → reject.
- Controller without `[Authorize]` and without `[SkipUserAuth]` on every
  action → reject.
- A new feature that throws `Exception` / `InvalidOperationException`
  instead of a domain exception in `Exceptions/` derived from
  `AppException` → reject.
- A feature PR without a `README.md` → reject.
- A feature PR that wires `AddS3FileService` / `AddRedisServices` /
  `AddOptiplantWebSocket` **without** the matching `appsettings.json`
  section → reject.
