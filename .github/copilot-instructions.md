# Copilot instructions — semillero_catalogo_api

ASP.NET Core 10 Web API built on the private NuGet **Optiplant.Core** (v1.0.273).
Same hard rules documented for Claude in `.claude/CLAUDE.md` — read that
file too if it exists. Skills ship pre-installed under `.github/skills/`
and `.claude/skills/`.

## Disciplina de trabajo

Piensa antes de actuar. Lee los archivos antes de escribir código.
Edita solo lo que cambia, no reescribas archivos enteros.
No releas archivos que ya hayas leído salvo que hayan cambiado.
No repitas código sin cambios en tus respuestas.
Sin preámbulos, sin resúmenes al final, sin explicar lo obvio.
Testea antes de dar por terminado.

## Ground rules

1. **Feature-based layout.** New functionality goes in `Features/<Name>/`
   with the **six category subfolders** `Controllers/`, `Services/`,
   `Interfaces/`, `Dtos/`, `Models/`, `Exceptions/`, plus
   `<Name>Extensions.cs` and `README.md` at the feature root. Never dump
   files directly at the feature root (apart from the two above) and
   never create top-level `Controllers/`, `Services/` or `Interfaces/`
   folders — they do not exist in this project.

2. **`[Authorize]` by default — it is NOT the same as `[SkipUserAuth]`.**
   Optiplant.Core has two pipelines:

   - **`[Authorize]` (internal flow, default)** — `UserAuthFilter`
     validates the JWT against the `userApplication` table. The caller
     must have obtained the token via `POST /Token/login`. No DB write
     to `login_tracking` on the request. Use for every domain endpoint
     humans hit from the web app.

   - **`[SkipUserAuth]` (external / audited flow)** — for webhooks,
     external API consumers and the login endpoint itself. The
     filter skips its check **but** `TrackingLoginMiddleware` writes
     one row to `login_tracking` per request inside a transaction. It
     is NOT "anonymous" — it is "audited external access". Read
     `skills/optiplant-auth/SKILL.md` §2.5 before marking anything
     with this attribute.

   Never use `[SkipUserAuth]` just because you do not want to deal with
   auth — it has a real DB cost on every request.

3. **Every feature requires a `README.md`** inside its folder with
   contract, curl example, response JSON, and error codes. Use
   `Features/WorkOrder/README.md` as the template.

4. **Every framework feature added requires an `appsettings.json`
   section in the same commit.** `AddS3FileService` → `AWS:S3`,
   `AddRedisServices` → `Redis`, `AddOptiplantWebSocket` → `WebSocket`,
   etc. See the `opc-appsettings` skill for the mandatory schema.

5. **DI is per-feature.** Each feature exposes
   `Add<Name>Feature(this IServiceCollection)`. `Shared/DependencyInjectionConfig.cs`
   aggregates them under `AddCustomServices()`. Do not scatter
   `services.AddScoped(...)` calls there.

6. **Responses go through `Results<T>`** from
   `Optiplant.Core.Services.Response`. No custom envelopes.

7. **Database access goes through `IDatabaseContextFactory`** from
   `Optiplant.Core.Context.Factories`. Parameterised queries only.
   Never `new SqlConnection()` directly.

   **`IDatabaseContext` is synchronous.** Always use `_context.Execute(...)`
   — never `ExecuteAsync`, never async ADO.NET methods inside the lambda.
   The connection does not support async command execution. Only use async
   database patterns if the task **explicitly** asks for it.

8. **Secrets in env vars, not `appsettings.json`.** `JWT_SECRET_KEY`
   (≥32 chars) is mandatory; the process fails fast without it.

9. **Nullable is on** — never suppress warnings.

10. **Never catch `Exception`.** `ExceptionHandlingMiddleware` is the
    single global catch. Domain errors derive from `AppException`.

11. **Async all the way down.** Propagate `CancellationToken`, no
    `.Result`, no `.Wait()`, no `async void`.

## Project layout (quick reference)

```
Features/<Name>/
  Controllers/<Name>Controller.cs    [Authorize] by default
  Services/<Name>Service.cs          sealed implementation
  Interfaces/I<Name>Service.cs       contract
  Dtos/<Thing>.cs                    public HTTP payloads (records)
  Models/<Thing>.cs                  internal POCOs (never exposed)
  Exceptions/<Name>SomeException.cs  AppException-derived, stable ErrorCode
  <Name>Extensions.cs                Add<Name>Feature() — feature root
  README.md                          API contract — feature root

Shared/
  DependencyInjectionConfig.cs       AddCustomServices() aggregates features

docs/
  OVERVIEW.md        architecture + Mermaid
  api/ db/ decisions/ project/   contract, schema, ADRs, requirements
```

Match namespace to folder path. A service under
`Features/WorkOrder/Services/` declares
`namespace semillero_catalogo_api.Features.WorkOrder.Services;`. The DI extension
at the feature root uses the short form `namespace semillero_catalogo_api.Features.WorkOrder;`.

## Development vs Production

`ASPNETCORE_ENVIRONMENT=Development` bypasses:
- JWT validation (`UserAuthFilter` short-circuits)
- Origin/CORS validation (all requests allowed)
- Shows Swagger at `/swagger`, `DetailedErrors=true`

A missing `[Authorize]` or broken `Origin` whitelist will pass locally
and break in Prod. Always run a Production-mode smoke test before
shipping.

## Documentation is automatic

The project ships a `docs/` tree with four automatic folders:

```
docs/api/          one file per controller — consumer contract
docs/db/           tables, FKs, transactions, schema.dbml, migrations/
docs/project/      product overview + requirements/<slug>.md
docs/decisions/    append-only ADRs — YYYY-MM-DD_<slug>.md
```

Five skills own this tree and must be invoked automatically:

- **`docs-api`** — any `*Controller.cs` / DTO / auth attribute / error
  code change regenerates `docs/api/<Feature>.md` **in the same commit**.
- **`docs-db`** — any schema change adds
  `docs/db/migrations/YYYYMMDD_NNN_<slug>.sql` and updates
  `docs/db/README.md` + `schema.dbml`. Migrations are append-only.
- **`docs-decisions`** — **fires without being asked** whenever the
  **user** takes an architectural decision (chose between options, broke
  a convention, adopted a library, set a constraint, deferred a choice).
  **Only fires on user-originated decisions** — never on autonomous AI
  implementation choices. Writes a new ADR under `docs/decisions/` in
  the same turn. Test: *Could the user reconstruct this from their own
  words in the chat?* If yes → ADR. If it was invisible to the user → skip.
- **`docs-requirements`** — per-requirement files in
  `docs/project/requirements/`.
- **`mermaid`** — **MANDATORY** for every diagram in every `.md` file.
  Plain-text boxes, ASCII art, pipes-and-arrows, hand-drawn diagrams,
  and screenshot pastes are **strictly prohibited** — replace them with
  Mermaid in the same commit. Called by the other `docs-*` skills, never bypassed.

Hard rules:

0. **Toda la documentación Markdown va en español.** Feature READMEs,
   `docs/api/`, `docs/db/`, `docs/project/`, `docs/decisions/` — todo en
   español. Comentarios en código: inglés. Nombres de rutas, campos JSON y
   valores de código no se traducen. Un README en inglés es rechazado.
1. Docs travel with code — PRs that change an endpoint without updating
   `docs/api/` are rejected; same for `docs/db/` on schema changes.
2. `docs-decisions` never asks permission. Silence = lost context. But
   it only captures **user decisions**, not AI implementation choices.
3. **Every diagram must be a Mermaid code block.** No exceptions. If a
   `.md` file has a text-based or ASCII diagram, replace it immediately.
4. ADRs are append-only — never rewrite Context/Decision/Alternatives
   of a past ADR; new situations get new ADRs that supersede old ones.
5. Cross-link: feature READMEs → `docs/api/` → `docs/db/` → ADRs.

Read the matching `.github/skills/docs-*/SKILL.md` or
`.github/skills/mermaid/SKILL.md` before writing docs.

## Naming and style

- `PascalCase` for types/methods, `camelCase` for parameters/locals,
  `_camelCase` for private readonly fields.
- File-scoped namespaces.
- Explicit types over `var` for non-obvious cases.
- Primary constructors are fine for Controllers and simple Services.
- One public type per file, same name as the file.

---

## Skills

<!-- skill: opc-project-structure | Decide where new files go inside the feature-based layout of an semillero_catalogo_api project — Features/<Name>/, the six category subfolders, DI extension, README. Use when creating any new file or reviewing PR file placement. File: .github/skills/opc-project-structure/SKILL.md -->
<!-- skill: opc-appsettings | Configure appsettings.json for Optiplant.Core features; covers all 5 mandatory sections, 3 opt-in sections (Redis/S3/WebSocket/Email), env vars, and the iron rule that config and code travel in the same commit. File: .github/skills/opc-appsettings/SKILL.md -->
<!-- skill: optiplant-auth | Handle JWT generation/validation, IJwtService, ITokenService, IUserAuthJWT, UserAuthFilter, and the [SkipUserAuth] vs [Authorize] pipeline decision with login_tracking side-effects. File: .github/skills/optiplant-auth/SKILL.md -->
<!-- skill: optiplant-context | Open database connections via IDatabaseContextFactory; covers IDatabaseContext, provider resolution (SqlServer/PostgreSql), DI registration, correlation id, and transactions. File: .github/skills/optiplant-context/SKILL.md -->
<!-- skill: optiplant-helpers | Database helpers: DbExecutor (fluent query API), BulkOperationHelpers (bulk inserts / temp tables), DataHelpers (manual DbDataReader extraction). Use for any SQL query, bulk insert, DTO mapping or transaction. File: .github/skills/optiplant-helpers/SKILL.md -->
<!-- skill: optiplant-response | Return HTTP responses via IResponseBuilder / Results<T>; covers the standard envelope, validation errors, correlation id, and when NOT to use the layer (exceptions, binary files, infra probes). File: .github/skills/optiplant-response/SKILL.md -->
<!-- skill: optiplant-security | Enforce the 8 non-negotiable security rules: SQL parameterisation via DbExecutor, secrets in env vars only, safe ILogger payloads (no PII/tokens), correct auth attributes, and dependency hygiene. File: .github/skills/optiplant-security/SKILL.md -->
<!-- skill: optiplant-exceptions | Create and throw AppException-derived domain exceptions; covers the full hierarchy (AppException, RequestLimitException, Auth exceptions), ErrorCode contract, and the global ExceptionHandlingMiddleware. File: .github/skills/optiplant-exceptions/SKILL.md -->
<!-- skill: optiplant-logging | Add ILogger<T> calls with correct structured placeholders, safe payloads (no PII/tokens/secrets), proper log levels, and correlation id propagation. Avoids Console.Write and double-logging. File: .github/skills/optiplant-logging/SKILL.md -->
<!-- skill: optiplant-sonar | Before committing any C# code or test, follow the Sonar rules that reject a PR (cognitive complexity <= 15, no nested ternaries, no empty blocks, LoggerMessage, GeneratedRegex, justified suppressions only) and check them locally. File: .github/skills/optiplant-sonar/SKILL.md -->
<!-- skill: quality-gates-sonarqube | Enforce the SonarQubeQAS profile (753 rules for JS/TS/React, C#/.NET and CSS): configured thresholds, cross-cutting rules, per-language catalogs indexed by topic, how to fix findings by rule key (S3776, S1481...) and a self-review checklist. Use whenever writing, reviewing or refactoring JS, TS, C# or CSS code. File: .github/skills/quality-gates-sonarqube/SKILL.md -->
<!-- skill: optiplant-async | Write correct async/await code: Task vs ValueTask, CancellationToken propagation, ConfigureAwait, and avoidance of .Result/.Wait deadlocks and async void. File: .github/skills/optiplant-async/SKILL.md -->
<!-- skill: optiplant-di-registration | Register services with the correct DI lifetime, TryAdd idempotency, IOptions<T> pattern, and single-entry-point rule via OptiplantCoreExtensions. File: .github/skills/optiplant-di-registration/SKILL.md -->
<!-- skill: optiplant-extensions | Add Add<Feature>/Use<Feature> extension methods; covers naming, chaining, TryAdd, the single entry point OptiplantCoreExtensions, and the UseOptiplantCore middleware pipeline order. File: .github/skills/optiplant-extensions/SKILL.md -->
<!-- skill: optiplant-filters | Add or debug ASP.NET action filters (UserAuthFilter, JsonFilter); covers global registration, attribute-driven short-circuit logic, and how filters consume DI. File: .github/skills/optiplant-filters/SKILL.md -->
<!-- skill: optiplant-middlewares | Add or debug Optiplant.Core HTTP middlewares; covers the 6 built-in middlewares, their order in UseOptiplantCore, correlation id propagation, and ExceptionHandlingMiddleware as the only global catch. File: .github/skills/optiplant-middlewares/SKILL.md -->
<!-- skill: optiplant-attributes | Author marker attributes ([SkipUserAuth], [CustomRequestLimit], [ColumnName]); covers AttributeTargets, AllowMultiple, and why attributes cannot receive DI. File: .github/skills/optiplant-attributes/SKILL.md -->
<!-- skill: optiplant-models | Create DTOs, POCOs and enums; decide between Model/ (framework-public) vs Services/<Area>/Models/ (service-private); covers anemic-model rule and nullable conventions. File: .github/skills/optiplant-models/SKILL.md -->
<!-- skill: optiplant-folder-decision | Decide which folder in Optiplant.Core a new class belongs in (Helpers vs Services, Filters vs Middlewares, Attributes, Model, Extensions) using the decision tree. File: .github/skills/optiplant-folder-decision/SKILL.md -->
<!-- skill: optiplant-redis | Cache data via IRedisCacheStore (typed API) or IRedisDB (low-level escape hatch); covers KeyGenerator, NoParams marker, TTL, cache invalidation, and AddRedisServices() registration. File: .github/skills/optiplant-redis/SKILL.md -->
<!-- skill: optiplant-s3 | Upload, download, delete, copy and generate presigned URLs for files in S3-compatible storage (AWS, MinIO, OVH); covers IS3FileService API, S3Options config, and exception hierarchy. File: .github/skills/optiplant-s3/SKILL.md -->
<!-- skill: optiplant-websocket | Add realtime endpoints via IWebSocketService; covers IConnectionManager, IWebSocketMessageHandler, broadcast, heartbeat, and UseOptiplantWebSocket wiring. File: .github/skills/optiplant-websocket/SKILL.md -->
<!-- skill: optiplant-mcp | Activate and configure the Optiplant.Core MCP service in this backend; covers the two Program.cs lines, the Mcp section and its env vars, the Suite registry (alta-mcp.sql), Claude connection and verification. File: .github/skills/optiplant-mcp/SKILL.md -->
<!-- skill: optiplant-mcp-tools | Write MCP tools ([McpServerToolType]/[McpServerTool]); covers naming, [McpToolClass], scope via [Authorize(Policy = McpPolicies.ScopePrefix + ...)], business errors, untrusted content and the new-tool checklist. File: .github/skills/optiplant-mcp-tools/SKILL.md -->
<!-- skill: docs-mcp | Document the backend MCP in docs/mcp/README.md and docs/mcp/<Feature>.md in the same PR as any tool, scope or error-code change. File: .github/skills/docs-mcp/SKILL.md -->
<!-- skill: optiplant-email | Send emails via IEmailError/EmailSender; covers SMTP config, automatic exception-email integration with ExceptionHandlingMiddleware, and the cuentasCorreos/correosExcepcion tables. File: .github/skills/optiplant-email/SKILL.md -->
<!-- skill: optiplant-nuget-api | Evolve the Optiplant.Core public NuGet API responsibly; covers SemVer discipline, [Obsolete] deprecation workflow, interface-evolution tactics, and consumer search before removing members. File: .github/skills/optiplant-nuget-api/SKILL.md -->
<!-- skill: docs-api | Auto-generate docs/api/<Feature>.md whenever a controller, DTO, auth attribute or error code changes; covers required sections, Results<T> envelope, and [Authorize] vs [SkipUserAuth] disclosure. File: .github/skills/docs-api/SKILL.md -->
<!-- skill: docs-db | Auto-generate migration files (YYYYMMDD_NNN_<slug>.sql) and update docs/db/README.md + schema.dbml whenever any table, column, index or FK changes. File: .github/skills/docs-db/SKILL.md -->
<!-- skill: docs-decisions | Write ADRs automatically — without being asked — whenever the USER takes an architectural decision: chose between options, broke a convention, adopted a library, set a constraint, or deferred a choice. ONLY user-originated decisions. NEVER autonomous AI implementation choices. File: .github/skills/docs-decisions/SKILL.md -->
<!-- skill: docs-requirements | Create or update requirement docs in docs/project/requirements/ when a requirement is introduced, scoped, expanded or closed. File: .github/skills/docs-requirements/SKILL.md -->
<!-- skill: mermaid | MANDATORY for every diagram in every .md file. Plain-text boxes, ASCII art, and screenshot diagrams are STRICTLY PROHIBITED — replace on sight. The only authorised way to produce any diagram in this project (flowchart, sequence, ER, C4, class, state, Gantt). Called by other docs-* skills, never bypassed. File: .github/skills/mermaid/SKILL.md -->

---

## Always-Load Skills

The following skills MUST be loaded automatically at the start of every coding task in this repository, without waiting for a trigger condition. Read their SKILL.md files before generating any code:

- **opc-project-structure** → `.github/skills/opc-project-structure/SKILL.md`  
  Governs where every new file goes. Mandatory before creating any controller, service, DTO, or exception.

- **optiplant-response** → `.github/skills/optiplant-response/SKILL.md`  
  Governs all HTTP responses. Every controller action must return via `Results<T>` / `IResponseBuilder` — no raw `Ok()`, no custom envelopes.

- **optiplant-security** → `.github/skills/optiplant-security/SKILL.md`  
  Governs the 8 non-negotiable security rules. Must be consulted whenever code touches SQL, secrets, JWT, logging, auth attributes, or `try/catch`.

- **optiplant-context** → `.github/skills/optiplant-context/SKILL.md`  
  Governs all database connection opening. Every service that runs SQL must go through `IDatabaseContextFactory` — never `new SqlConnection()`.

- **optiplant-helpers** → `.github/skills/optiplant-helpers/SKILL.md`  
  Governs all database query execution. Every SELECT, INSERT, UPDATE, DELETE, bulk operation, or manual reader mapping must use `DbExecutor`, `BulkOperationHelpers`, or `DataHelpers` — never `ServerHelpers`.
