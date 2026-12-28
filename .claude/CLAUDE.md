# CLAUDE.md — semillero_catalogo_api

Project-specific rules for this ASP.NET Core 10 backend built on
**Optiplant.Core** (private NuGet, v1.0.273).

The 31 skills (23 `optiplant-*`, 2 `opc-*` and 6 for documentation: `docs-*` and `mermaid`) ship **pre-installed**
under [.claude/skills/](skills/). Read [skills/README.md](skills/README.md)
for the full index. Always consult the relevant skill **before** writing
code that touches auth, database, responses, filters, middleware or any
other framework concern.

## 0. Disciplina de trabajo

Piensa antes de actuar. Lee los archivos antes de escribir código.
Edita solo lo que cambia, no reescribas archivos enteros.
No releas archivos que ya hayas leído salvo que hayan cambiado.
No repitas código sin cambios en tus respuestas.
Sin preámbulos, sin resúmenes al final, sin explicar lo obvio.
Testea antes de dar por terminado.

---

## 1. What this project is

- ASP.NET Core 10 Web API consuming the `Optiplant.Core` NuGet package.
- **Organised by feature**, not by layer. Every slice of functionality
  lives under `Features/<Name>/` and ships its own controller, service,
  interface, DI extension, DTOs and README.
- `Program.cs` is intentionally tiny: `AddOptiplantCoreWithUrls()` +
  `AddCustomServices()` + `UseOptiplantCore()`. **Do not** rewire the
  framework's middleware pipeline from here.

## 2. Hard rules (enforced on review)

1. **Feature-based layout is mandatory.** New functionality goes in
   `Features/<Name>/`, **never** in top-level `Controllers/`, `Services/`
   or `Interfaces/` folders — those folders do not exist in this project
   on purpose. Inside every feature, files live under the six category
   subfolders `Controllers/`, `Services/`, `Interfaces/`, `Dtos/`,
   `Models/`, `Exceptions/` — not dumped at the feature root. See
   `skills/opc-project-structure/SKILL.md`.

2. **`[Authorize]` is the default, and it is NOT interchangeable with
   `[SkipUserAuth]`.** Optiplant.Core exposes two distinct pipelines and
   you must pick the right one for every new endpoint:

   - **`[Authorize]` (internal flow, default)** — the caller is a
     human using the web app. `UserAuthFilter` validates the JWT and
     calls `userValidateApp(user)` which does a `SELECT` on the
     `userApplication` table. The caller **must** have logged in via
     `POST /Token/login`. No row is written to `login_tracking` for
     these calls. Use this for every domain endpoint your users hit.

   - **`[SkipUserAuth]` (external / audited flow)** — the caller is a
     **machine**: an external API consumer, a webhook, or the `/Token/login` endpoint itself. `UserAuthFilter`
     skips its own check, **but** `TrackingLoginMiddleware` captures the
     request body + response envelope and issues a transactional
     `INSERT INTO login_tracking (controller, method, verb, body,
     id_correlation, id_status)` on every single call. This is **not**
     free. Health probes must NOT use this flow: `/health/live` and
     `/health/ready` are minimal-endpoint health checks that bypass it.
     See `skills/optiplant-auth/SKILL.md` §2.5 for the full pipeline
     comparison and the checklist before applying the attribute.

   Never leave a controller undecorated. Never use `[SkipUserAuth]` as
   "this endpoint is public" — it is an opt-in to a different auth
   mode with a real DB side-effect.

3. **Every feature requires a `README.md`** inside its own folder with:
   contract summary, curl example(s), response envelope JSON, error
   codes table. No merge without it. Template: [Features/WorkOrder/README.md](../Features/WorkOrder/README.md).

4. **Every framework feature added requires an `appsettings.json`
   section in the same commit.** Enabling `AddS3FileService`,
   `AddRedisServices`, `AddOptiplantWebSocket`, etc. without the
   matching config section is a bug that only shows up at startup in
   Production. See `skills/opc-appsettings/SKILL.md`
   for the exact schema.

5. **Every new Service has an Interface + registration in its own feature
   extension.** Do not add `services.AddScoped` calls to
   `Shared/DependencyInjectionConfig.cs` directly — keep each feature
   self-contained and expose a single `Add<Feature>Feature()` method.

6. **Responses always go through `Results<T>`** from
   `Optiplant.Core.Services.Response`. Never build raw JSON or custom
   envelope types. See `skills/optiplant-response`.

7. **Database access goes through `IDatabaseContextFactory`** from
   `Optiplant.Core.Context.Factories`. Never `new SqlConnection()`
   directly. Parameterised queries only — no string concatenation into
   SQL. See `skills/optiplant-context` and `skills/optiplant-security`.

   **`IDatabaseContext` is synchronous.** Always use `_context.Execute(...)`
   — never `ExecuteAsync`, never async ADO.NET methods (`ExecuteReaderAsync`,
   `ExecuteNonQueryAsync`, etc.) inside the lambda. The underlying connection
   does not support async command execution. Only use async database patterns
   if the task **explicitly** asks for it.

8. **Secrets never land in `appsettings.json`.** Use env vars.
   `JWT_SECRET_KEY` (≥32 chars) is mandatory at startup.

9. **Never suppress nullable warnings.** `<Nullable>enable</Nullable>` is on.

10. **Never catch `Exception`.** `ExceptionHandlingMiddleware` is the
    single global catch — domain errors derive from `AppException`.
    See `skills/optiplant-exceptions`.

11. **Async all the way down.** Every I/O method is `async`, returns
    `Task`/`Task<T>`, and propagates `CancellationToken`. No `.Result`,
    no `.Wait()`. See `skills/optiplant-async`.

12. **DTO syntax is mandatory and has two distinct shapes depending on use:**

    - **DB-mapping DTOs** (passed to `ToDto<T>()`, `ToListDto<T>()`, or
      `BulkOperationHelpers`) **must** be a `class` with a public
      parameterless constructor and `public { get; set; }` on every
      mapped property. Using `record`, `struct`, or `init`-only setters
      silently breaks the auto-mapper.

    - **Response/request DTOs** that are never fed to the DB helpers
      **may** be `record`, but must still declare every property with
      `public { get; set; }` and a safe default for non-nullable
      reference types (`= default!`). Positional record syntax
      (`record Foo(string Bar)`) and properties without the `public`
      modifier are **forbidden** — they produce `init`-only or private
      members that cannot be deserialized or mapped.

    ```csharp
    // ✅ DB-mapping DTO — class, public { get; set; }, safe defaults
    public class UserRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
    }

    // ✅ Response DTO — record allowed, but public { get; set; } mandatory
    public sealed record UserResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
    }

    // ❌ Positional record — generates init-only props, breaks mappers
    public sealed record UserResponse(int Id, string Name);

    // ❌ Missing public — property is private, never mapped
    public sealed record UserResponse
    {
        string Name { get; set; }   // ← private by default!
    }
    ```

    See `skills/optiplant-helpers/SKILL.md` §1.3 DTO Requirements and
    `skills/optiplant-models/SKILL.md` §4a.

## 3. Project layout

Every feature has the **same six category subfolders** plus a DI
extension file at the root plus a README. Keep all six even when empty:
consistency beats terseness.

```
semillero_catalogo_api/
├── Program.cs
├── Features/                                     # EVERY domain slice lives here
│   ├── Health/                                   # health checks /health/live and /health/ready
│   │   ├── HealthExtensions.cs                   # AddHealthFeature() + MapHealthFeature()
│   │   └── README.md
│   └── WorkOrder/                                # canonical [Authorize] + DB example
│       ├── Controllers/WorkOrderController.cs
│       ├── Services/WorkOrderService.cs
│       ├── Interfaces/IWorkOrderService.cs
│       ├── Dtos/WorkOrderResponse.cs
│       ├── Models/WorkOrderState.cs
│       ├── Exceptions/                           # AppException-derived
│       ├── WorkOrderExtensions.cs                # AddWorkOrderFeature() — feature root
│       └── README.md
├── Shared/
│   └── DependencyInjectionConfig.cs              # AddCustomServices() aggregates features
├── docs/
│   ├── OVERVIEW.md                               # architecture + Mermaid
│   └── api/ db/ decisions/ project/              # contract, schema, ADRs, requirements
├── .claude/ + .github/                           # assistants + skills
├── Dockerfile                                    # hardened, non-root, HEALTHCHECK
└── semillero-catalogo-api.csproj
```

**Namespace rule:** match the full folder path. A service under
`Features/WorkOrder/Services/` declares
`namespace semillero_catalogo_api.Features.WorkOrder.Services;`, not the flat
`namespace semillero_catalogo_api.Features.WorkOrder;`. The only exception is the
DI extension file at the feature root, which uses the short namespace.
See `skills/opc-project-structure/SKILL.md` §3.1 for examples.

## 4. How to add a new feature

1. Duplicate [Features/WorkOrder](../Features/WorkOrder/) as `Features/<Name>/`.
2. Rename every identifier from `WorkOrder*` to `<Name>*` (controller,
   service, interface, extension, DTOs, folder).
3. Replace the SQL / business logic with the real implementation.
   Remember: `IDatabaseContextFactory`, parameterised queries, DTOs,
   envelope responses.
4. Rewrite the feature `README.md` for the new contract.
5. Register the feature in `Shared/DependencyInjectionConfig.cs`:
   `services.Add<Name>Feature();`.
6. If the feature needs a framework capability (S3, Redis, WebSocket,
   extra DB connection, Email) update `appsettings.json` in the
   **same commit**. Do not skip this step — see rule #4 above.
7. `dotnet build` — zero warnings is the baseline.

## 5. Development vs Production

`ASPNETCORE_ENVIRONMENT=Development` short-circuits several framework
checks. Know exactly what is bypassed locally:

- **JWT validation** — `UserAuthFilter` skips the check. Endpoints
  marked `[Authorize]` are reachable without a token in Dev.
- **Origin/CORS** — `OriginMiddleware` allows every protocol, domain,
  method and header regardless of the `Origin` config.
- **Swagger** — exposed at `/swagger`.
- **Detailed errors** — stack traces surface in the response envelope.

**Consequence:** a missing `[Authorize]` or a broken `Origin` whitelist
passes locally and fails on deploy. Always run a Production-mode smoke
test before shipping. Full detail in the `opc-appsettings` skill.

## 6. Environment variables

| Variable                | Required | Purpose                                   |
|-------------------------|:--------:|-------------------------------------------|
| `JWT_SECRET_KEY`        | ✅        | Signing key, ≥32 chars — else startup dies |
| `ASPNETCORE_ENVIRONMENT`| ✅        | `Development` / `Production` — see §5      |
| `OPC_NUGET_PAT`         | ✅ build  | Injected into nuget.config at restore time |
| `ASPNETCORE_URLS`       | ❌        | Kestrel bind URL                           |
| `PATH_BASE`             | ❌        | Reverse-proxy mount                        |

## 7. Documentation and decisions are automatic

The project ships a `docs/` tree with four folders that live and die by
a single rule: **the assistant maintains them without being asked**.

```
docs/
├── api/            # one file per controller — consumer contract
├── db/             # tables, relationships, transactions, DBML, migrations
├── project/        # product overview + requirements/<slug>.md
└── decisions/      # append-only ADRs (YYYY-MM-DD_<slug>.md)
```

Five project-level skills own this tree. Invoke them automatically —
the user should never have to say "document this":

| Skill | Fires when… | Output |
|---|---|---|
| `docs-api` | any `*Controller.cs` / DTO / auth attribute / `ErrorCode` change | regenerate `docs/api/<Feature>.md` in the same commit |
| `docs-db` | new migration, table/column/index/FK change, cross-table transaction | new `docs/db/migrations/YYYYMMDD_NNN_<slug>.sql` + update `docs/db/README.md` + `schema.dbml` |
| `docs-decisions` ⭐ | **any architectural decision** — chose between options, broke a convention, adopted a library, set a constraint, deferred a choice | new `docs/decisions/YYYY-MM-DD_<slug>.md` **without asking permission** |
| `docs-requirements` | large requirement introduced, scoped, expanded or closed | new or updated `docs/project/requirements/<slug>.md` |
| `mermaid` ⭐ | any diagram needed anywhere in the project | the single authorised way to produce flowcharts, sequence, state, class, ER, or C4 diagrams — called **by** the other docs skills, never bypassed |

**Idioma de la documentación: español obligatorio.**
Todo archivo de documentación del proyecto — `README.md` de cada feature,
`docs/api/`, `docs/db/`, `docs/project/`, `docs/decisions/` y cualquier
archivo `.md` escrito en este repositorio — **debe estar redactado en español**.
Comentarios en código: inglés. Documentación Markdown: español. Sin excepciones.

**Rules of engagement:**

1. **`docs-decisions` only captures USER decisions.** The trigger is
   always a decision the user made, confirmed, or explicitly accepted —
   not an autonomous AI implementation choice. Ask: *Could the user
   reconstruct this decision from their own words in the chat?* If yes
   → ADR. If Claude chose it silently while coding → skip it.
   When the user is involved, write the ADR without asking permission,
   in the same turn. Silence is not neutral — it is permanent loss of context.
2. **Docs travel with code.** A PR that changes an endpoint without
   updating `docs/api/` is rejected. Same for `docs/db/` on schema
   changes. This is enforced in review, not aspirational.
3. **Mermaid is mandatory for every diagram in every `.md` file.**
   Plain-text boxes, ASCII art, pipes-and-arrows, hand-drawn diagrams,
   and screenshot pastes are **strictly prohibited** — encountering one
   means replacing it with Mermaid in the same commit.
   When `docs-requirements`, `docs-db`, or any other skill needs a
   diagram, it calls `mermaid` with the purpose, chart type, actors,
   and flow — it does not generate Mermaid code inline.
4. **ADRs are append-only.** Never rewrite *Context*, *Decision*, or
   *Alternatives* of a past ADR. New situations get new ADRs that
   supersede old ones.
5. **Cross-link everywhere.** From feature READMEs, from `docs/api/`,
   from `docs/db/`, from `docs/project/requirements/`, back to the
   ADR that justifies the choice. An ADR nobody references is dead.

Read the relevant `SKILL.md` under `.claude/skills/docs-*` or
`.claude/skills/mermaid/` **before** writing documentation — they are
the authoritative spec for format and naming.

---

## 8. Installed skills

Full index inside `.claude/skills/README.md`. Highlights:

| Area                         | Skill                          |
|------------------------------|--------------------------------|
| **Feature-based layout**     | `opc-project-structure` (project) |
| **Mandatory appsettings**    | `opc-appsettings` (project)    |
| JWT, tokens, `[SkipUserAuth]`| `optiplant-auth`               |
| Database factory / providers | `optiplant-context`            |
| `Results<T>`, envelope       | `optiplant-response`           |
| Action filters               | `optiplant-filters`            |
| HTTP middleware pipeline     | `optiplant-middlewares`        |
| `AppException` hierarchy     | `optiplant-exceptions`         |
| Logging rules                | `optiplant-logging`            |
| Sonar rules (zero new issues in the PR files) | `optiplant-sonar`, `quality-gates-sonarqube` |
| SQL, secrets, PII            | `optiplant-security`           |
| Async, CancellationToken     | `optiplant-async`              |
| DI lifetimes                 | `optiplant-di-registration`    |
| Extension methods            | `optiplant-extensions`         |
| Attribute authoring          | `optiplant-attributes`         |
| Models / DTOs                | `optiplant-models`             |
| Helpers (pure)               | `optiplant-helpers`            |
| Redis / S3 / WebSocket / Email | `optiplant-redis`, `-s3`, `-websocket`, `-email` |
| MCP (Model Context Protocol) server | `optiplant-mcp`, `optiplant-mcp-tools`, `docs-mcp` |

---

## 9. Skills

<!-- skill: opc-project-structure | Decide where new files go inside the feature-based layout of an semillero_catalogo_api project — Features/<Name>/, the six category subfolders, DI extension, README. Use when creating any new file or reviewing PR file placement. File: .claude/skills/opc-project-structure/SKILL.md -->
<!-- skill: opc-appsettings | Configure appsettings.json for Optiplant.Core features; covers all 5 mandatory sections, 3 opt-in sections (Redis/S3/WebSocket/Email), env vars, and the iron rule that config and code travel in the same commit. File: .claude/skills/opc-appsettings/SKILL.md -->
<!-- skill: optiplant-auth | Handle JWT generation/validation, IJwtService, ITokenService, IUserAuthJWT, UserAuthFilter, and the [SkipUserAuth] vs [Authorize] pipeline decision with login_tracking side-effects. File: .claude/skills/optiplant-auth/SKILL.md -->
<!-- skill: optiplant-context | Open database connections via IDatabaseContextFactory; covers IDatabaseContext, provider resolution (SqlServer/PostgreSql), DI registration, correlation id, and transactions. File: .claude/skills/optiplant-context/SKILL.md -->
<!-- skill: optiplant-helpers | Database helpers: DbExecutor (fluent query API), BulkOperationHelpers (bulk inserts / temp tables), DataHelpers (manual DbDataReader extraction). Use for any SQL query, bulk insert, DTO mapping or transaction. File: .claude/skills/optiplant-helpers/SKILL.md -->
<!-- skill: optiplant-response | Return HTTP responses via IResponseBuilder / Results<T>; covers the standard envelope, validation errors, correlation id, and when NOT to use the layer (exceptions, binary files, infra probes). File: .claude/skills/optiplant-response/SKILL.md -->
<!-- skill: optiplant-security | Enforce the 8 non-negotiable security rules: SQL parameterisation via DbExecutor, secrets in env vars only, safe ILogger payloads (no PII/tokens), correct auth attributes, and dependency hygiene. File: .claude/skills/optiplant-security/SKILL.md -->
<!-- skill: optiplant-exceptions | Create and throw AppException-derived domain exceptions; covers the full hierarchy (AppException, RequestLimitException, Auth exceptions), ErrorCode contract, and the global ExceptionHandlingMiddleware. File: .claude/skills/optiplant-exceptions/SKILL.md -->
<!-- skill: optiplant-logging | Add ILogger<T> calls with correct structured placeholders, safe payloads (no PII/tokens/secrets), proper log levels, and correlation id propagation. Avoids Console.Write and double-logging. File: .claude/skills/optiplant-logging/SKILL.md -->
<!-- skill: optiplant-sonar | Before committing any C# code or test, follow the Sonar rules that reject a PR (cognitive complexity <= 15, no nested ternaries, no empty blocks, LoggerMessage, GeneratedRegex, justified suppressions only) and check them locally. File: .claude/skills/optiplant-sonar/SKILL.md -->
<!-- skill: quality-gates-sonarqube | Enforce the SonarQubeQAS profile (753 rules for JS/TS/React, C#/.NET and CSS): configured thresholds, cross-cutting rules, per-language catalogs indexed by topic, how to fix findings by rule key (S3776, S1481...) and a self-review checklist. Use whenever writing, reviewing or refactoring JS, TS, C# or CSS code. File: .claude/skills/quality-gates-sonarqube/SKILL.md -->
<!-- skill: optiplant-async | Write correct async/await code: Task vs ValueTask, CancellationToken propagation, ConfigureAwait, and avoidance of .Result/.Wait deadlocks and async void. File: .claude/skills/optiplant-async/SKILL.md -->
<!-- skill: optiplant-di-registration | Register services with the correct DI lifetime, TryAdd idempotency, IOptions<T> pattern, and single-entry-point rule via OptiplantCoreExtensions. File: .claude/skills/optiplant-di-registration/SKILL.md -->
<!-- skill: optiplant-extensions | Add Add<Feature>/Use<Feature> extension methods; covers naming, chaining, TryAdd, the single entry point OptiplantCoreExtensions, and the UseOptiplantCore middleware pipeline order. File: .claude/skills/optiplant-extensions/SKILL.md -->
<!-- skill: optiplant-filters | Add or debug ASP.NET action filters (UserAuthFilter, JsonFilter); covers global registration, attribute-driven short-circuit logic, and how filters consume DI. File: .claude/skills/optiplant-filters/SKILL.md -->
<!-- skill: optiplant-middlewares | Add or debug Optiplant.Core HTTP middlewares; covers the 6 built-in middlewares, their order in UseOptiplantCore, correlation id propagation, and ExceptionHandlingMiddleware as the only global catch. File: .claude/skills/optiplant-middlewares/SKILL.md -->
<!-- skill: optiplant-attributes | Author marker attributes ([SkipUserAuth], [CustomRequestLimit], [ColumnName]); covers AttributeTargets, AllowMultiple, and why attributes cannot receive DI. File: .claude/skills/optiplant-attributes/SKILL.md -->
<!-- skill: optiplant-models | Create DTOs, POCOs and enums; decide between Model/ (framework-public) vs Services/<Area>/Models/ (service-private); covers anemic-model rule and nullable conventions. File: .claude/skills/optiplant-models/SKILL.md -->
<!-- skill: optiplant-folder-decision | Decide which folder in Optiplant.Core a new class belongs in (Helpers vs Services, Filters vs Middlewares, Attributes, Model, Extensions) using the decision tree. File: .claude/skills/optiplant-folder-decision/SKILL.md -->
<!-- skill: optiplant-redis | Cache data via IRedisCacheStore (typed API) or IRedisDB (low-level escape hatch); covers KeyGenerator, NoParams marker, TTL, cache invalidation, and AddRedisServices() registration. File: .claude/skills/optiplant-redis/SKILL.md -->
<!-- skill: optiplant-s3 | Upload, download, delete, copy and generate presigned URLs for files in S3-compatible storage (AWS, MinIO, OVH); covers IS3FileService API, S3Options config, and exception hierarchy. File: .claude/skills/optiplant-s3/SKILL.md -->
<!-- skill: optiplant-websocket | Add realtime endpoints via IWebSocketService; covers IConnectionManager, IWebSocketMessageHandler, broadcast, heartbeat, and UseOptiplantWebSocket wiring. File: .claude/skills/optiplant-websocket/SKILL.md -->
<!-- skill: optiplant-mcp | Activate and configure the Optiplant.Core MCP service in this backend; covers the two Program.cs lines, the Mcp section and its env vars, the Suite registry (alta-mcp.sql), Claude connection and verification. File: .claude/skills/optiplant-mcp/SKILL.md -->
<!-- skill: optiplant-mcp-tools | Write MCP tools ([McpServerToolType]/[McpServerTool]); covers naming, [McpToolClass], scope via [Authorize(Policy = McpPolicies.ScopePrefix + ...)], business errors, untrusted content and the new-tool checklist. File: .claude/skills/optiplant-mcp-tools/SKILL.md -->
<!-- skill: docs-mcp | Document the backend MCP in docs/mcp/README.md and docs/mcp/<Feature>.md in the same PR as any tool, scope or error-code change. File: .claude/skills/docs-mcp/SKILL.md -->
<!-- skill: optiplant-email | Send emails via IEmailError/EmailSender; covers SMTP config, automatic exception-email integration with ExceptionHandlingMiddleware, and the cuentasCorreos/correosExcepcion tables. File: .claude/skills/optiplant-email/SKILL.md -->
<!-- skill: optiplant-nuget-api | Evolve the Optiplant.Core public NuGet API responsibly; covers SemVer discipline, [Obsolete] deprecation workflow, interface-evolution tactics, and consumer search before removing members. File: .claude/skills/optiplant-nuget-api/SKILL.md -->
<!-- skill: docs-api | Auto-generate docs/api/<Feature>.md whenever a controller, DTO, auth attribute or error code changes; covers required sections, Results<T> envelope, and [Authorize] vs [SkipUserAuth] disclosure. File: .claude/skills/docs-api/SKILL.md -->
<!-- skill: docs-db | Auto-generate migration files (YYYYMMDD_NNN_<slug>.sql) and update docs/db/README.md + schema.dbml whenever any table, column, index or FK changes. File: .claude/skills/docs-db/SKILL.md -->
<!-- skill: docs-decisions | Write ADRs automatically — without being asked — whenever an architectural decision is taken: chose between options, broke a convention, adopted a library, set a constraint, or deferred a choice. File: .claude/skills/docs-decisions/SKILL.md -->
<!-- skill: docs-requirements | Create or update requirement docs in docs/project/requirements/ when a requirement is introduced, scoped, expanded or closed. File: .claude/skills/docs-requirements/SKILL.md -->
<!-- skill: mermaid | The only authorised way to produce any diagram in this project (flowchart, sequence, ER, C4, class, state, Gantt); hand-drawn or screenshot diagrams are rejected. Called by other docs-* skills. File: .claude/skills/mermaid/SKILL.md -->

---

## 10. Always-Load Skills

The following skills MUST be loaded automatically at the start of every coding task in this repository, without waiting for a trigger condition. Read their SKILL.md files before generating any code:

- **opc-project-structure** → `.claude/skills/opc-project-structure/SKILL.md`  
  Governs where every new file goes. Mandatory before creating any controller, service, DTO, or exception.

- **optiplant-response** → `.claude/skills/optiplant-response/SKILL.md`  
  Governs all HTTP responses. Every controller action must return via `Results<T>` / `IResponseBuilder` — no raw `Ok()`, no custom envelopes.

- **optiplant-security** → `.claude/skills/optiplant-security/SKILL.md`  
  Governs the 8 non-negotiable security rules. Must be consulted whenever code touches SQL, secrets, JWT, logging, auth attributes, or `try/catch`.

- **optiplant-context** → `.claude/skills/optiplant-context/SKILL.md`  
  Governs all database connection opening. Every service that runs SQL must go through `IDatabaseContextFactory` — never `new SqlConnection()`.

- **optiplant-helpers** → `.claude/skills/optiplant-helpers/SKILL.md`  
  Governs all database query execution. Every SELECT, INSERT, UPDATE, DELETE, bulk operation, or manual reader mapping must use `DbExecutor`, `BulkOperationHelpers`, or `DataHelpers` — never `ServerHelpers`.
