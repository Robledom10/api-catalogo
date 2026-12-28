---
name: docs-requirements
description: "Use when: starting work on a large requirement, adding a new use case to an existing requirement, changing the scope of a feature, or when a requirement is formally deferred or closed. Covers: the docs/project/requirements/ folder contract, the per-requirement file structure (scope, use cases, related features, diagrams, ADRs), linking to feature READMEs, and when to invoke the `mermaid` skill for engineering diagrams. Trigger keywords: requirement, use case, user story, scope, feature spec, docs/project, requirements folder, business case, actor, main flow, alternate flow, postcondition."
---

# docs-requirements — Requirement documentation skill

This skill owns [docs/project/requirements/](../../../docs/project/requirements/).
It runs whenever a **large requirement** — a cohesive piece of business
functionality — is introduced, scoped, expanded, or closed.

A "large requirement" is something that spans one or more features,
tables, and use cases. It is **not** a bug fix, a refactor, or an
individual endpoint — those belong in commit messages, feature READMEs,
or `docs/api/`.

---

## 1. When this skill runs

- A new large requirement is identified (conversation, ticket,
  stakeholder ask).
- A new use case is added to an existing requirement.
- The scope of a requirement is formally changed (explicit in/out).
- A requirement is closed or deferred.
- A requirement acquires a non-trivial flow that warrants a diagram.

---

## 2. File naming

```
docs/project/requirements/<slug>.md
```

`<slug>` is kebab-case. No numeric prefix — order is not meaningful
and files are indexed alphabetically.

Examples:

```
user-onboarding.md
order-fulfillment.md
reporting-dashboard.md
```

---

## 3. Required structure

Every requirement file follows this outline. The template lives in
[docs/project/requirements/README.md](../../../docs/project/requirements/README.md).

```md
# <Requirement title>

> One paragraph: what the requirement is in business terms. Who is
> the user, what are they trying to do, why does it matter?

## Scope
- **In scope.** Bulleted list.
- **Out of scope.** Explicit list of what this requirement does NOT cover.

## Use cases
### UC-<N>: <short title>
- **Actor.** Who triggers it.
- **Preconditions.** What must be true before.
- **Main flow.** Happy path, step by step.
- **Alternate flows.** Errors, retries, edge cases.
- **Postconditions.** What is true after.
- **Data touched.** Tables (link `docs/db/README.md`) + DTOs (link `docs/api/<Feature>.md`).

## Related features
Links to every `Features/<Name>/README.md` that implements a slice.

## Diagrams
Engineering diagrams via the `mermaid` skill (never hand-drawn).

## Open questions and ADRs
Links to `docs/decisions/`. Unresolved questions stay here until an
ADR is written.
```

---

## 4. Diagrams — always via the `mermaid` skill

A requirement is a good home for diagrams when the flow is non-trivial:

- **Sequence diagram** — when several services interact per use case.
- **State diagram** — when the requirement introduces a status
  machine (order, ticket, job).
- **Flowchart** — for alternate-flow branching.
- **C4 component diagram** — when the requirement crosses several
  features.

Never draw diagrams by hand. Always call the **`mermaid`** skill so
style, colours, and arrow semantics stay consistent across the project.

---

## 5. Linking discipline

A requirement file is the hub that connects:

- `Features/<Name>/README.md` (implementation)
- `docs/api/<Feature>.md` (consumer contract)
- `docs/db/README.md` §1–§3 (data shape)
- `docs/decisions/YYYY-MM-DD_<slug>.md` (ADRs)

If you change a requirement file, check the backlinks in these places
and update them if necessary.

---

## 6. What does NOT belong in a requirement file

- Implementation detail (goes in `Features/<Name>/README.md`).
- API request/response samples (go in `docs/api/<Feature>.md`).
- SQL, migrations, or schema (go in `docs/db/`).
- The reason we rejected an alternative approach — that is an **ADR**,
  opened via `docs-decisions`.
- Progress tracking (use the ticket tracker).

---

## 7. Checklist

- [ ] File name is `<slug>.md`, kebab-case, no prefix.
- [ ] One paragraph business description at the top.
- [ ] Scope section has both *In scope* and *Out of scope* lists.
- [ ] Every use case has actor, preconditions, main flow, alternate
      flows, postconditions, and data touched.
- [ ] *Related features* lists every `Features/<Name>/README.md` slice.
- [ ] Non-trivial flows have a Mermaid diagram from the `mermaid` skill.
- [ ] Open questions are either resolved or linked to an ADR.
- [ ] Backlinks from feature READMEs and `docs/api/` point back here.
