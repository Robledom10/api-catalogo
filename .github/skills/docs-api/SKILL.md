---
name: docs-api
description: "Use when: creating or editing a *Controller.cs in Features/<Name>/Controllers/, adding/removing/renaming an endpoint, changing a request or response DTO, changing the auth attribute ([Authorize]/[SkipUserAuth]), adding an error code, or any change that affects how a caller consumes the API. Covers: the per-controller consumer doc in docs/api/<Feature>.md, required sections, how to read the Results<T> envelope, [Authorize] vs [SkipUserAuth] disclosure, and the iron rule that docs and controllers travel together. Trigger keywords: controller, endpoint, route, [HttpGet], [HttpPost], [HttpPut], [HttpDelete], Response<T>, Results<T>, IResponseBuilder, docs/api, API documentation, curl, request shape, response envelope, error code, SkipUserAuth docs."
---

# docs-api — Consumer API documentation skill

Every public endpoint in this project must have a **consumer-facing**
Markdown file under [docs/api/](../../../docs/api/). This skill owns
that folder and runs automatically whenever a controller or its
surface changes.

---

## 1. When this skill runs

Activate automatically on any of these events:

- A new `*Controller.cs` is created in `Features/<Name>/Controllers/`.
- An endpoint is added, removed, or renamed in an existing controller.
- A request DTO or response DTO is changed.
- The auth attribute on a controller or action changes
  (`[Authorize]` ↔ `[SkipUserAuth]`).
- A new `ErrorCode` is introduced or an existing one changes meaning.
- A validation rule on a request DTO changes.

In every one of those cases, regenerate or update
`docs/api/<Feature>.md` **in the same commit** as the code change.

---

## 2. Idioma — español obligatorio

Todo archivo bajo `docs/api/` **debe estar redactado en español**.
Títulos, descripciones de endpoints, notas de auth, tablas de errores,
ejemplos curl comentados — todo en español. Los nombres de campos JSON,
rutas y valores de código se dejan tal cual (no se traducen).

## 3. Iron rule

> **Docs and controllers travel together.** A PR that adds, renames or
> changes an endpoint without updating `docs/api/<Feature>.md` is
> rejected. No exceptions.

---

## 3. File naming

One file per feature. File name = feature folder name. No suffix.

| Controller path                                             | Doc path                   |
|-------------------------------------------------------------|----------------------------|
| `Features/Health/Controllers/HealthController.cs`           | `docs/api/Health.md`       |
| `Features/Diagnostico/Controllers/DiagnosticoController.cs` | `docs/api/Diagnostico.md`  |

If a feature has more than one controller (rare — usually a design
smell), document them as separate `##` sections inside the same file.

---

## 4. Required sections

Every `docs/api/<Feature>.md` file has:

1. **Title + one-sentence business need.** Why this feature exists.
2. **Endpoints.** One `###` per action method, in the order they
   appear in the controller.
3. **For each endpoint:**
   - HTTP verb + route
   - Auth mode — `[Authorize]` (default) or `[SkipUserAuth]` (audited
     external flow — disclose the `login_tracking` DB write)
   - One-line summary + one-line business need
   - Request table (param, in=query/body/route, type, required, notes)
   - Response envelope JSON sample (real `Results<T>` shape)
   - Errors table (HTTP, ErrorCode, trigger condition)
   - Curl example

The exact template lives in [docs/api/README.md](../../../docs/api/README.md).

---

## 5. The `Results<T>` envelope — read it from source, never invent

Response shape comes from `Optiplant.Core.Services.Response.Results<T>`
and always looks like this:

```json
{
  "status": 200,
  "data":   { },
  "errors": null,
  "correlationId": "..."
}
```

Never document a custom envelope. Never omit fields. If the controller
returns `Results<SomeDto>`, open `SomeDto` and include every field.

---

## 6. Auth disclosure

Every endpoint block must state its auth mode and — when
`[SkipUserAuth]` is used — say so **prominently**:

> ⚠️ **Audited external flow.** This endpoint uses `[SkipUserAuth]`.
> `TrackingLoginMiddleware` writes one row to `login_tracking` per
> call, inside a transaction, with the request body and response
> envelope. Factor that into rate-limit and cost planning.

If you are unsure which mode applies, read
[.claude/skills/optiplant-auth/SKILL.md](../optiplant-auth/SKILL.md) §2.5.

---

## 7. What NOT to put in `docs/api/`

- Implementation detail. That belongs in `Features/<Name>/README.md`.
- Database queries or SQL.
- Private DTOs or `Models/` types.
- Long prose about architecture — link to
  [docs/OVERVIEW.md](../../../docs/OVERVIEW.md) instead.
- Decisions about *why* the endpoint was shaped this way — those go to
  [docs/decisions/](../../../docs/decisions/) as ADRs.

---

## 8. Checklist

- [ ] `docs/api/<Feature>.md` exists and was updated in this commit.
- [ ] Every action method has its own `###` block.
- [ ] Request table lists every route/query/body parameter.
- [ ] Response sample matches the real `Results<T>` envelope.
- [ ] Errors table lists every `ErrorCode` the action can return.
- [ ] Curl example is copy-pasteable and includes auth header when needed.
- [ ] `[SkipUserAuth]` endpoints carry the audited-flow warning.
- [ ] No implementation detail leaked into the doc.
- [ ] If the change represents an architectural decision, an ADR was
      opened (see `docs-decisions` skill).
