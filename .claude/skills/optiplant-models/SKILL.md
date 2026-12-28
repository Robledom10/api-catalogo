---
name: optiplant-models
description: "Use when: creating a DTO, POCO, enum or value object in Optiplant.Core, or deciding whether it belongs in Model/ (framework-public) vs Services/<Area>/Models/ (service-private). Covers: the Model/ folder inventory (RequestJWT, LoginAudit, StatusTypes, UserModel), the anemic-model rule, breaking-change discipline for public models, nullable conventions, and when to move a DTO into a service subfolder. Trigger keywords: DTO, POCO, Model, RequestJWT, LoginAudit, StatusTypes, UserModel, enum, public API model, anemic, breaking change model."
---

# Optiplant.Core — Models Guide

Types under `Model/` are the **framework's public data contracts** — they travel across layers, are exposed to consumers of the NuGet, and appear in the signatures of public services. A renamed property or a removed enum value breaks every API that references it. Everything in `Model/` must be anemic, immutable-ish, and evolved with the same discipline as any other public API surface.

---

## 1. When to use / When NOT to use

**Use this skill when:**
- You're creating a new DTO/POCO/enum and choosing where it lives.
- You're modifying an existing `Model/` type and need to understand the blast radius.
- You're tempted to add a method like `UserModel.IsAdmin()` or `LoginAudit.Save()`.
- You're deciding between `Model/` (framework-wide) and `Services/<Area>/Models/` (service-private).

**Do NOT use this skill for:**
- Database entities → those live in consumer APIs, not here. Optiplant.Core is infrastructure, not a domain layer.
- Request/response envelopes → use `Response<T>` / `Results<T>` from `Services/Response/` (see `optiplant-response`).
- Options classes bound to `IOptions<T>` → those live next to the extension that binds them (see `optiplant-di-registration`).
- Validation attributes on DTOs → use `System.ComponentModel.DataAnnotations` directly.

---

## 2. `Model/` inventory

Every file under `Model/` is framework-public and part of the NuGet API surface.

| File | Type | Used by | Notes |
|---|---|---|---|
| `RequestJWT.cs` | `class` | JWT claims extraction during token issuance / `UserAuthFilter` flow. | Two fields: `Name`, `Id_correlation`. |
| `LoginAudit.cs` | `class` | `DbLoginAuditoryHandler` → `cuentasCorreos` / login audit tables. | `ApiName`, `required IdCorrelation`, `Fecha`. |
| `StatusTypes.cs` | `enum` | `TrackingLoginMiddleware` inserts `StatusTypes.OK` or `ERROR` into `login_tracking.id_status`. | `OK = 1`, `ERROR = 2`. Explicit integer values — **never** change them. |

Additionally, **service-private** models live under each service:

| Folder | Examples |
|---|---|
| `Services/Auth/Model/` | `UserModel`, `AccionModel`, `AuthJWTDTO`, `UserSessionModel`, `EnvVarModel` (exposed to consumers via `UserModel.Env_vars`). |
| `Services/Email/Models/` | `EmailAccount`, `RequestMetadataError`. |
| `Services/<Other>/Models/` | DTOs specific to that service. |

---

## 3. `Model/` vs `Services/<Area>/Models/` — the decision

```
Is the type referenced by more than one folder (Middlewares, Filters, Services/Auth, Services/Email, ...)?
├── Yes → Model/
│        AND it is public API of the NuGet — apply §5 breaking-change rules.
│
└── No  → Services/<Area>/Models/ (or /Dtos/)
         Private to that service. Renaming a property is safe within the folder.
```

**Concrete calls:**
- `LoginAudit` → referenced by `Services/Auth/` **and** `Services/Email/` → ✅ `Model/`.
- `RequestJWT` → referenced by `Services/Auth/Services/TokenService.cs` **and** `Filters/UserAuthFilter.cs` / `Middlewares/ExceptionHandlingMiddleware.cs` → ✅ `Model/`.
- `StatusTypes` → written from `TrackingLoginMiddleware`, read from any service logging a status → ✅ `Model/`.
- `UserModel` → only consumed by `Services/Auth/` (returned from session endpoints) → ⚠️ **could** live in `Model/` but today stays in `Services/Auth/Model/` because the Auth service owns it end-to-end. The pragmatic rule: if exactly one `Services/<Area>/` folder imports it, keep it local.
- `AccionModel`, `AuthJWTDTO` → only used inside `Services/Auth/` → ✅ `Services/Auth/Model/`.
- `EmailAccount` → only used inside `Services/Email/` → ✅ `Services/Email/Models/`.

---

## 4. The anemic-model rule

Models in Optiplant.Core are **data containers**. No logic, no methods beyond simple auto-properties. Every computed value goes into a service or a helper.

```csharp
// ✅ Anemic, correct
namespace Optiplant.Core.Model;

public class LoginAudit
{
    public string ApiName { get; set; }
    public required string IdCorrelation { get; set; }
    public DateTime Fecha { get; set; }
}

// ❌ Logic on the model
public class LoginAudit
{
    // ...
    public bool IsRecent() => (DateTime.UtcNow - Fecha) < TimeSpan.FromHours(1); // ❌ move to a helper/service
    public void Save(IDatabaseContext db) { /* ... */ }                          // ❌ belongs in a repository
}
```

**Why:** a model with methods pulls in dependencies, hides state changes, and fights serialization. Keep the contract dumb; put the behavior in services.

---

## 5. Breaking-change discipline for `Model/` types

Because every type in `Model/` is NuGet-public, the rules from CLAUDE.md §6.1 apply in full. See `optiplant-nuget-api` for the detailed deprecation workflow.

| Change | Breaking? | How to evolve |
|---|---|---|
| Add a new property with a default | ❌ non-breaking | Add it. Consumers ignore it until they opt in. |
| Add a new optional (nullable) property | ❌ non-breaking | Same. |
| Rename a property | ✅ **breaking** | Add the new name, mark the old with `[Obsolete]`, remove in next major. |
| Change a property's type (e.g. `int` → `long`) | ✅ **breaking** | Add a new property (`IdLong`), deprecate the old. |
| Remove a property | ✅ **breaking** | Deprecate first (`[Obsolete(error: false)]`), remove in next major after consumers migrate. |
| Add a new enum value | ⚠️ **mostly safe**, but risky if consumers `switch` without a default | Prefer appending to the end of the enum; document. |
| Rename or delete an enum value | ✅ **breaking** | Deprecate the name via `[Obsolete]` on the enum member, or introduce a new one alongside. |
| Change an explicit enum integer | ✅ **breaking** (DB breakage!) | Never. `StatusTypes.OK = 1` is persisted in `login_tracking.id_status` — changing it corrupts history. |
| Make a nullable property `required` | ✅ **breaking** | Don't. Add it as nullable, coordinate a migration, then tighten in a major version. |
| Inherit from a new base class | ✅ **breaking** | Avoid inheritance in `Model/` entirely (see §7). |

### Deprecation example

```csharp
public class UserModel
{
    [Obsolete("Use DisplayName instead. Will be removed in Optiplant.Core v2.0.", error: false)]
    public string NameAndUser { get; set; }

    public string DisplayName { get; set; } // new, replaces NameAndUser
}
```

---

## 6. Nullable and `required`

`<Nullable>enable</Nullable>` is on. Be explicit.

```csharp
public class LoginAudit
{
    public string? ApiName { get; set; }            // genuinely optional
    public required string IdCorrelation { get; set; } // must be supplied by the caller
    public DateTime Fecha { get; set; }             // value type, no null
}
```

**Rules of thumb:**
- Use `required` for properties that must be set in the object initializer — fails compilation if omitted. Preferred for correlation ids, primary keys, anything the rest of the system can't recover from.
- Use `string?` (nullable) for genuinely optional fields.
- Use `string` (non-nullable, not required) only if you provide a safe default (`= string.Empty;`) — otherwise the compiler warns.
- Never turn a non-nullable property into `required` in a minor version — that's a breaking change on every caller that used the parameterless constructor.

---

## 7. Read-only collections

Expose collections as `IReadOnlyList<T>` / `IReadOnlyDictionary<TKey, TValue>` whenever possible. Mutable `List<T>` properties leak internal state across service boundaries and make threading assumptions brittle.

```csharp
// ⚠️ Today — mutable, matches existing UserModel shape
public class UserModel
{
    public List<AccionModel> Acciones { get; set; }
    public List<int> Id_apps_by_role { get; set; }
}

// ✅ Preferred for new models
public class UserModel
{
    public IReadOnlyList<AccionModel> Acciones { get; init; } = Array.Empty<AccionModel>();
    public IReadOnlyList<int> IdAppsByRole { get; init; } = Array.Empty<int>();
}
```

Existing models keep the mutable shape for backward compatibility. For **new** models, prefer `IReadOnlyList<T>` + `init` accessors.

---

## 8. Enums — the `StatusTypes` case

```csharp
namespace Optiplant.Core.Model;

public enum StatusTypes
{
    OK    = 1,
    ERROR = 2
}
```

**Key rules:**
- Explicit integer values are **persisted** in `login_tracking.id_status`. Renumbering or reusing a value silently corrupts historical rows.
- Adding a new value is safe **only if** consumers' `switch` statements have a `default` clause. If they don't, the new value lands in the `default` branch — better than a `NotSupportedException`, but still document the addition in the changelog.
- Never remove an enum value. Mark it `[Obsolete]` at most. The database still holds rows referencing the old integer.

### ✅ Adding a new value correctly

```csharp
public enum StatusTypes
{
    OK      = 1,
    ERROR   = 2,
    TIMEOUT = 3   // ← new, appended, new integer
}
```

---

## 9. Rules

1. **`Model/` is public API.** Every type here is on the NuGet surface. Follow §5 before touching an existing member.
2. **Anemic models only.** No methods beyond auto-properties, no business logic, no DI, no `ILogger`, no `IDatabaseContext`.
3. **Service-private DTOs live next to the service.** `Services/<Area>/Models/` — not `Model/`.
4. **Prefer `required`** for fields the rest of the system cannot recover from.
5. **Use `string?`** for optional strings; use `string` only with a safe default.
6. **Read-only collections for new models.** `IReadOnlyList<T>` + `init`. Existing mutable lists stay as-is for compat.
7. **No inheritance chains.** Models should be flat. If you need polymorphism, that's domain logic → move it into a service.
8. **Enums: explicit integer values, append-only.** Never renumber, never remove — the values are in the database.
9. **Do not mix DB entities with DTOs.** Optiplant.Core doesn't own persistence entities; it ships contracts. Consumer APIs have their own entity classes.
10. **Breaking changes follow `optiplant-nuget-api`** — `[Obsolete]`, new member, communicate to consumers, remove in the next major.

---

## 10. Anti-patterns

```csharp
// ❌ Logic on a model
public class UserModel
{
    public bool IsAdmin() => Rol == "Admin"; // move to UserExtensions or a UserService
}

// ❌ Model depending on a service
public class LoginAudit
{
    private readonly IDatabaseContext _db; // ❌ models have no dependencies
    public LoginAudit(IDatabaseContext db) => _db = db;
    public void Save() { /* ... */ }
}

// ❌ Mutating an enum's integer value
public enum StatusTypes
{
    OK    = 100, // ❌ was 1, now 100 — every historical row is broken
    ERROR = 200,
}

// ❌ Renaming a property without [Obsolete]
public class RequestJWT
{
    public string CorrelationId { get; set; } // ❌ used to be Id_correlation — silent breaking change
}

// ❌ Inheritance in Model/
public class BaseAudit { public DateTime Fecha { get; set; } }
public class LoginAudit : BaseAudit { /* ... */ } // ❌ couples subclasses to a shared contract

// ❌ Mutable collections exposed without IReadOnlyList<T>
public class UserModel
{
    public List<int> AllPermissions { get; } = new(); // callers can mutate shared state
}

// ❌ Making a nullable required in a minor version
public class LoginAudit
{
    public required string ApiName { get; set; } // ❌ used to allow null → breaking
}

// ❌ Putting a service-specific DTO in Model/
// File: Model/AzureBlobMetadataDto.cs → belongs in Services/AzureBlob/Models/ instead
```

---

## 11. Checklist when adding or changing a model

- [ ] Picked the correct folder — `Model/` for framework-wide, `Services/<Area>/Models/` for service-private.
- [ ] Class has only auto-properties — no methods, no DI, no `ILogger`.
- [ ] Nullable/`required` annotations are explicit and match the real contract.
- [ ] Collections use `IReadOnlyList<T>` + `init` for new code (existing mutable shapes stay for compat).
- [ ] If adding an enum value → appended at the end with a **new** integer value. Consumers have `default` branches or have been reviewed.
- [ ] If renaming/removing a member → marked the old one `[Obsolete]`, added the new one, opened a ticket to remove in the next major.
- [ ] No inheritance chains introduced.
- [ ] DB entities are **not** imported from consumer repos.
- [ ] Change is documented in the PR description as a NuGet API surface change.
- [ ] If the change is breaking, downstream consumers have been notified (CLAUDE.md §11).

---

## 12. Related skills

- `optiplant-nuget-api` — full breaking-change workflow, `[Obsolete]` pattern, version discipline.
- `optiplant-folder-decision` — the `Model/` vs `Services/<Area>/Models/` call.
- `optiplant-response` — why `Response<T>` and `Results<T>` live outside `Model/` (they're response contracts, not domain DTOs).
- `optiplant-di-registration` — where `*Options` classes (bound to `IOptions<T>`) live, and why they're **not** in `Model/`.
- `optiplant-exceptions` — why domain errors are types in `Exceptions/`, not flags on models.
