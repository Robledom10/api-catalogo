---
name: optiplant-nuget-api
description: "Use when: adding or changing any public type, method, property or interface in Optiplant.Core, adding a NuGet dependency, or removing/renaming an existing public member. Covers: the 'every public is API' principle, CI versioning (1.0.<BUILD>), SemVer discipline, [Obsolete] deprecation workflow, interface-evolution tactics, dependency hygiene and the 'search consumers first' process. Trigger keywords: breaking change, Obsolete, SemVer, public API, NuGet, deprecate, version, consumer, public type, framework API, PackageReference."
---

# Optiplant.Core — Public API & NuGet Discipline

`Optiplant.Core` ships as a NuGet package consumed by **every** Optiplant API. Every `public` type in this repo is part of a contract that other teams depend on. This skill turns CLAUDE.md §6 and §11 into an actionable workflow.

---

## 1. When to use / When NOT to use

**Apply this skill when:**
- Marking any type, method, property, field, enum, constant as `public`.
- Changing the signature of an existing public member (parameters, return type, generic constraints, nullability).
- Renaming any public member or parameter.
- Removing a public member.
- Adding a method to a public interface.
- Adding, upgrading, downgrading or removing a `<PackageReference>` in `Optiplant.Core.csproj`.
- Deciding whether a new class needs to be `public` or can stay `internal`.

**Do NOT apply when:**
- Editing `internal` / `private` members only.
- Changing the body of a public method without touching its signature, contract, or documented behavior.
- Fixing a pure bug where the observable behavior becomes *what callers already expected*.

---

## 2. Key facts about the package

| Attribute | Value | Source |
|---|---|---|
| Package id | `Optiplant.Core` | `Optiplant.Core.csproj` |
| Target framework | `net10.0` | `Optiplant.Core.csproj` |
| Nullable | `enable` | `Optiplant.Core.csproj` |
| Version scheme | `1.0.<BITBUCKET_BUILD_NUMBER>` auto by CI | CLAUDE §4 |
| QA feed | `optiplant-qa-core` (on merge to `02_CALIDAD`) | CLAUDE §4 |
| Prod feed | `optiplant-core` (on merge to `04_PRODUCTIVO`) | CLAUDE §4 |
| Static analysis | SonarQube on every PR to `01_DESARROLLO` | CLAUDE §4 |

### The `<Version>` tag is CI-owned

```xml
<!-- Optiplant.Core.csproj -->
<Version>1.0.1</Version>  <!-- DO NOT EDIT — replaced by CI with $BITBUCKET_BUILD_NUMBER -->
```

Never bump this manually. If you think you need to, you're fighting the pipeline.

---

## 3. "Every public is API" — the guiding principle

Before you type `public`, answer:

1. **Is this really meant for consumers to call?** If not → `internal`.
2. **Is the name stable?** A rename = breaking.
3. **Can I live with this shape for months?** Public types outlive PRs.
4. **Does it expose mutable state?** Prefer `IReadOnlyList<T>`, `IReadOnlyDictionary<TK,TV>`, `init` properties.
5. **Is it in `Model/`?** Then it's double-public — see CLAUDE §2.1.2 `Model/`. Every property rename there is a breaking change.

### Default to `internal`

```csharp
// ✅ helper used only inside the Email service
internal static class SmtpClientPool { ... }

// ✅ DTO that never leaves the Auth service
internal sealed record LoginAttemptSnapshot(int UserId, DateTime At);

// ❌ public "just in case"
public class SmtpClientPool { ... }
```

`internal` members can be freely renamed, restructured, and deleted. Make that your default; escalate to `public` only when a consumer must reference the type.

---

## 4. What counts as a breaking change

| Change | Breaking? | Notes |
|---|---|---|
| Adding a new public class | ❌ No | Safe. |
| Adding a new method to a public **class** | ❌ No | Safe. |
| Adding a new method to a public **interface** | ✅ Yes | Every consumer implementation breaks. Use default interface members or `IFooV2`. |
| Adding an overload to an existing method | ⚠️ Sometimes | Safe unless it creates ambiguity at call sites. |
| Renaming a public method / property / class | ✅ Yes | Binary + source break. |
| Renaming a parameter | ✅ Yes (source break) | Breaks callers that use named arguments. |
| Changing a parameter type | ✅ Yes | Even between interface and implementation. |
| Changing the return type | ✅ Yes | Even a covariant change (`List<T>` → `IEnumerable<T>`). |
| Adding a required parameter | ✅ Yes | Add an overload instead; deprecate the old. |
| Adding an optional parameter with a default | ⚠️ Source-compatible, binary-breaking | Consumers must recompile. Prefer a new overload. |
| Making a field/property nullable (`string` → `string?`) | ⚠️ API-shape change | Breaks consumers with `<Nullable>enable</Nullable>`. |
| Making a field/property non-nullable (`string?` → `string`) | ✅ Yes | Callers passing null now compile-error or NRE. |
| Removing a public member | ✅ Yes | Always. |
| Changing a class to `sealed` | ✅ Yes | Breaks consumer subclasses. |
| Changing a class from `sealed` to non-sealed | ❌ No | Safe. |
| Moving a type to a different namespace | ✅ Yes | Callers must edit `using`. |
| Upgrading a `PackageReference` major version | ⚠️ Transitive break | Every consumer gets the new transitive version. Review CVEs and compatibility. |

---

## 5. The `[Obsolete]` workflow

Never delete or rename a public member in one step. Follow the staged deprecation:

### Step 1 — Introduce the new API

```csharp
// New, preferred overload
public static IServiceCollection AddOptiplantCore(
    this IServiceCollection services,
    Action<CoreOptions> configure)
{
    services.Configure(configure);
    // ... existing wiring
    return services;
}
```

### Step 2 — Mark the old one `[Obsolete]`

```csharp
[Obsolete(
    "Use AddOptiplantCore(Action<CoreOptions>) instead. This overload will be removed after 2026-07-01.",
    error: false)]
public static IServiceCollection AddOptiplantCore(this IServiceCollection services)
{
    // forward to the new API with defaults so old callers keep working
    return services.AddOptiplantCore(_ => { });
}
```

- `error: false` → warning only; consumer builds still succeed.
- The message **must** name the replacement and a removal date/version.
- Keep the old method forwarding to the new one so behavior is identical.

### Step 3 — Wait at least one release cycle

- Communicate to the consumer teams (see CLAUDE §11).
- Let the deprecation ride through `02_CALIDAD` and `04_PRODUCTIVO`.
- Consumers migrate at their own pace.

### Step 4 — Flip `error: true`

```csharp
[Obsolete("Removed. Use AddOptiplantCore(Action<CoreOptions>).", error: true)]
public static IServiceCollection AddOptiplantCore(this IServiceCollection services)
    => throw new NotSupportedException("AddOptiplantCore() has been removed.");
```

Now consumer builds fail. Give one more release cycle before actual removal.

### Step 5 — Delete

Only after confirming via cross-repo search that **no** consumer references the obsolete member.

---

## 6. Interface evolution — the hardest case

Adding a method to a public interface is a breaking change for every consumer that implements it. Two approved escape hatches:

### Option A — Default interface method (C# 8+)

```csharp
public interface ILoginAuditoryHandler
{
    int ValidateApiKeyInfo(AuthJWTModel model);
    Task OnFailedLoginAuditory(HttpContext context, int apiId);

    // NEW — has a default body so existing implementers don't break
    Task OnSuccessfulLoginAuditory(HttpContext context, int apiId)
        => Task.CompletedTask;
}
```

Trade-off: consumers can't call the new method via a variable typed as the base interface from pre-C# 8 code. Acceptable in this framework (net10.0 everywhere).

### Option B — New interface `IFooV2`

```csharp
public interface ILoginAuditoryHandlerV2 : ILoginAuditoryHandler
{
    Task OnSuccessfulLoginAuditory(HttpContext context, int apiId);
}
```

The framework then checks:

```csharp
if (handler is ILoginAuditoryHandlerV2 v2)
    await v2.OnSuccessfulLoginAuditory(context, apiId);
```

Use this when default interface methods don't fit (e.g., the new method must not have a silent default).

### ❌ Never

```csharp
// ❌ silently breaks every consumer implementing ILoginAuditoryHandler
public interface ILoginAuditoryHandler
{
    int ValidateApiKeyInfo(AuthJWTModel model);
    Task OnFailedLoginAuditory(HttpContext context, int apiId);
    Task OnSuccessfulLoginAuditory(HttpContext context, int apiId); // NEW, no default
}
```

---

## 7. Dependency hygiene (CLAUDE §6.2)

Every `PackageReference` in `Optiplant.Core.csproj` becomes a transitive dependency of every consumer API.

### Rules

- **Minimize.** Add a dependency only if the BCL genuinely doesn't cover the need.
- **Prefer `Microsoft.*` / `System.*`** over third parties for equivalent functionality.
- **Never reference application projects** (`*.API`, `*.Web`, `*.Worker`) — only other NuGets.
- **Security packages** (`Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Data.SqlClient`, `Npgsql`, `System.Formats.Asn1`) must stay on supported versions. Never downgrade. Upgrade promptly on CVE.
- **Never use third-party crypto** — use `System.Security.Cryptography` from the BCL (see `optiplant-security` R8).
- **Version bumps are reviewed**: check the changelog, run the consumer builds locally if feasible, watch SonarQube for new warnings.

### Example — current package set (as of `Optiplant.Core.csproj`)

```xml
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="8.0.8" />
<PackageReference Include="Microsoft.Data.SqlClient" Version="6.0.2" />
<PackageReference Include="Microsoft.Extensions.Configuration" Version="8.0.0" />
<PackageReference Include="Npgsql" Version="9.0.3" />
<PackageReference Include="StackExchange.Redis" Version="2.10.1" />
<PackageReference Include="AWSSDK.S3" Version="3.7.307" />
<PackageReference Include="System.Formats.Asn1" Version="8.0.1" />
```

Adding a new line here = decision with architectural weight. Justify it in the PR description.

---

## 8. Configuration must go through `IOptions<T>` (CLAUDE §6.3)

The framework **never** reads `appsettings.json` directly from a service. Configuration crosses the boundary only via:

1. `IOptions<TOptions>` injected into services.
2. `IConfiguration` passed as a parameter to an `Add<Feature>` extension method in `Extensions/`.

```csharp
// ✅ in Extensions/AddOptiplantRedis.cs
public static IServiceCollection AddOptiplantRedis(
    this IServiceCollection services,
    IConfiguration config)
{
    services.Configure<RedisOptions>(config.GetSection("Redis"));
    services.TryAddSingleton<IRedisClient, RedisClient>();
    return services;
}

// ✅ in Services/Redis/RedisClient.cs
public RedisClient(IOptions<RedisOptions> options)
{
    _connectionString = options.Value.ConnectionString
        ?? throw new InvalidOperationException("Redis:ConnectionString not configured.");
}

// ❌ service reaching into IConfiguration directly
public RedisClient(IConfiguration config)
{
    _connectionString = config["Redis:ConnectionString"]!;
}
```

See also `optiplant-di-registration` and `optiplant-extensions`.

---

## 9. The "modify existing functionality" process (CLAUDE §11)

1. **Search consumers first.** Before changing a public method, grep the consumer API repos for call sites. If you can't enumerate them, you can't modify.
2. **Create the new API next to the old.** Don't edit the old signature in place.
3. **Deprecate** the old one with `[Obsolete]` + migration message.
4. **Communicate** the change to the consumer teams with a deadline.
5. **Wait** — at minimum one release cycle (`01_DESARROLLO` → `02_CALIDAD` → `04_PRODUCTIVO`).
6. **Remove** only after consumers have migrated.

Skipping any of these steps in the name of "it's just a rename" will break production for a sibling team.

---

## 10. Rules (N1–N10)

### N1 — The `<Version>` tag is CI-owned
Never edit it manually. CI rewrites it on each build.

### N2 — Default to `internal`
A type is `public` only if a consumer must reference it. `internal` is free to change.

### N3 — No rename without deprecation
Renaming any public member (including parameters) is a breaking change. Use the `[Obsolete]` workflow.

### N4 — No removal without deprecation
Public members are deleted only after a full deprecation cycle and consumer migration verification.

### N5 — Interfaces evolve with default members or `IFooV2`
Never add a method to an existing public interface without one of these escape hatches.

### N6 — Parameter renames are breaking
Because named arguments exist. Either add an overload or deprecate the old signature.

### N7 — Dependencies are minimized and reviewed
Every new `PackageReference` is a transitive dep for every consumer. Justify in the PR. Never downgrade security packages. No third-party crypto.

### N8 — No application projects referenced
The framework depends on NuGets only — never on `*.API` / `*.Web` projects.

### N9 — Configuration crosses only via `IOptions<T>` or `IConfiguration` parameter
Services never read `appsettings.json` directly.

### N10 — SonarQube Blocker/Critical = no merge
PRs with Blocker or Critical issues do not merge to `01_DESARROLLO` (CLAUDE §12).

---

## 11. Anti-patterns

```csharp
// ❌ N1: hand-editing the version
<Version>2.0.0</Version>

// ❌ N2: public "just in case"
public class InternalHelper { ... }

// ❌ N3: rename in place
// before
public void SendEmail(...) { }
// after — silently breaks all callers
public void DispatchEmail(...) { }

// ❌ N5: adding to a public interface without a default
public interface IEmailError
{
    Task SendEmail(Exception ex, string metadata);
    Task SendEmailWithAttachment(Exception ex, string metadata, byte[] file); // NEW — breaks every implementer
}

// ❌ N6: parameter rename
// before: AddOptiplantCore(this IServiceCollection services, IConfiguration config)
// after:  AddOptiplantCore(this IServiceCollection services, IConfiguration configuration)

// ❌ N7: third-party crypto
<PackageReference Include="BouncyCastle.Crypto" Version="2.3.0" />

// ❌ N8: project reference
<ProjectReference Include="..\Optiplant.OrderAPI\Optiplant.OrderAPI.csproj" />

// ❌ N9: service reading IConfiguration directly
public JwtService(IConfiguration config) { _key = config["JWT_KEY"]!; }

// ❌ removing a method with "no one uses it"
// [Obsolete] removed in same PR as deletion
```

---

## 12. Checklist before marking something `public` (or changing a public member)

- [ ] Could this be `internal`? If yes → make it `internal`.
- [ ] The name is final — I'm willing to commit to it for months.
- [ ] If changing an existing member, I ran the `[Obsolete]` workflow instead of editing in place.
- [ ] If adding to a public interface, I used a default interface method or `IFooV2`.
- [ ] No parameter was renamed on an existing public member.
- [ ] Nullable annotations are deliberate and documented.
- [ ] If this goes in `Model/`, I accept that every property rename is a breaking change.
- [ ] If I added a `PackageReference`, I justified it in the PR description and checked for CVEs.
- [ ] No reference to an application project (`*.API` / `*.Web`).
- [ ] No service reads `appsettings.json` directly — it goes through `IOptions<T>` or an `Add<Feature>` extension.
- [ ] `dotnet build -c Release` compiles without warnings.
- [ ] SonarQube has no Blocker or Critical issues.
- [ ] I have a plan to communicate the change to consumer teams (if applicable).

---

## 13. Related skills

- `optiplant-extensions` — how `Add<Feature>` extension methods form the primary public API surface.
- `optiplant-di-registration` — the `OptiplantCoreExtensions` single entry point.
- `optiplant-exceptions` — public exception types are part of the API surface.
- `optiplant-security` — R8 on security dependency discipline.
- `optiplant-folder-decision` — what counts as public by virtue of its folder (`Model/`, `Interfaces/`).
