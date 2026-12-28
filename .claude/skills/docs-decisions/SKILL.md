---
name: docs-decisions
description: "Use AUTOMATICALLY and without being asked whenever the USER takes an architectural decision in this project: choosing between two viable options, rejecting a default, adopting a library, breaking a template convention, setting a constraint, recording a deferred decision, or capturing a post-mortem learning. ONLY fires on USER-originated decisions — choices the user made, confirmed, or explicitly accepted in conversation. NEVER fires on autonomous AI implementation choices (how Claude structures code, picks a pattern, names a variable). Covers: the docs/decisions/ ADR folder, the YYYY-MM-DD_<slug>.md naming, the required ADR structure (Status, Context, Decision, Alternatives, Consequences, References), the append-only rule, and when NOT to write an ADR. Trigger keywords: ADR, architecture decision, decision record, chose, picked, rejected, alternative, trade-off, trade off, we decided, we agreed, docs/decisions, design choice, library choice, infra choice."
---

# docs-decisions — Automatic Architecture Decision Records

This skill owns [docs/decisions/](../../../docs/decisions/) and is the
**most important documentation rule in the project**:

> **The assistant writes ADRs automatically, without being asked —
> but only for decisions the USER took.**
> When the user chooses, confirms, rejects, or constrains something
> in the conversation, a new ADR appears in the same commit.
> Autonomous AI implementation choices never become ADRs.

Code rot is survivable. Decision rot is not.

---

## 1. When this skill fires (auto-trigger)

### The decisive test — whose decision is it?

Before writing an ADR, ask: **Was the user actively involved in this decision?**

An ADR qualifies when the **user**:

- explicitly chose between options that were presented or discussed,
- confirmed an architectural direction proposed in the conversation,
- rejected a default, convention, or alternative,
- stated a constraint or preference the project must honour,
- approved a trade-off after it was described to them, or
- discovered a constraint the hard way (post-mortem) and decided how to address it.

An ADR does **not** qualify when **the AI**:

- chose an implementation detail on its own (how to structure a method,
  which internal pattern to use, how to name a variable),
- picked a default coding approach without presenting alternatives to the user,
- made a micro-decision while generating boilerplate or filling in scaffolding.

The signal: **Could the user reconstruct this decision from their own words
in the chat?** If yes → write the ADR. If the decision was invisible to the
user → skip it.

### Qualifying triggers

Fire automatically the moment any of these happens **and the user was involved**:

- Two or more viable options were compared and the user chose one.
- A template convention, default, or framework behaviour was
  deliberately broken at the user's direction.
- A library, runtime, or infrastructure choice was made by or with the user.
- A constraint was introduced that the rest of the codebase must
  respect (e.g. "all dates in UTC", "no EF Core", "30-day
  retention on `login_tracking`").
- A choice was deliberately deferred by the user (an ADR can record a
  conscious non-decision with a review date).
- A bug or incident revealed a constraint the team did not know about
  (post-mortem → user decides the corrective path → ADR).

The assistant does **not** ask permission. It writes the ADR, links
it from the touched code or docs, and continues with the work.

---

## 2. When NOT to write an ADR

- Autonomous AI implementation choices — how the assistant decided to
  structure a method, organize a class, name a variable, or pick an
  internal coding pattern. If the user was never presented the choice
  and never confirmed it, it is not their decision to record.
- Bug fixes whose rationale fits in the commit message.
- Cosmetic refactors (renaming, formatting, dead-code removal).
- Decisions already written verbatim in [CLAUDE.md](../../CLAUDE.md)
  or an existing ADR — link instead of duplicating.
- Trivial, reversible preferences with no downstream impact.

When in doubt: **was the user involved?** If yes → write the ADR.
If it was an invisible AI choice → skip it.

---

## 3. File naming

```
YYYY-MM-DD_<slug>.md
```

- `YYYY-MM-DD` — the date the decision was taken. Because the
  assistant writes ADRs at decision time, this almost always matches
  the commit date.
- `<slug>` — short kebab-case. Descriptive enough to grep.

Examples:

```
2026-04-15_migration-runner-dbup.md
2026-04-20_reject-ef-core.md
2026-05-02_login-tracking-retention-30-days.md
```

---

## 4. Required ADR structure

Every file under `docs/decisions/` follows this outline exactly. The
file template lives in [docs/decisions/README.md](../../../docs/decisions/README.md).

```md
# ADR: <one-line title>

- **Status:** Proposed | Accepted | Superseded by <link> | Deprecated
- **Date:** YYYY-MM-DD
- **Deciders:** names or roles
- **Tags:** area, feature, infra, security, data

## Context
<what situation forced a decision; constraints; trigger>

## Decision
<the chosen option in one paragraph — specific, named, versioned>

## Alternatives considered
### Option A: <name>
- Pros / Cons / Why rejected

### Option B: <name>
- Pros / Cons / Why rejected

## Consequences
- **Positive.** <what gets easier>
- **Negative.** <what gets harder>
- **Follow-ups.** <work items, migrations, follow-up ADRs>

## References
<tickets, PRs, related ADRs, external articles>
```

Never skip *Alternatives considered*. The single most valuable
section of an ADR is the one that says what we *didn't* do and why.

---

## 5. Append-only and linkable

- **Append-only.** You may edit *Status* and add *Follow-ups*. You
  may not rewrite *Context*, *Decision*, or *Alternatives* of a past
  ADR. A new situation gets a new ADR that supersedes the old one.
- **Supersession.** When an ADR replaces another, update the old
  one's status to `Superseded by <relative link>` and keep the file
  in place. Never delete ADRs.
- **Cross-link.** From feature READMEs, from `docs/db/`, from
  `docs/api/`, from `CLAUDE.md`. An ADR nobody references is dead.
- **Index.** `docs/decisions/README.md` has an index table. Add a
  row whenever you create a new ADR.

---

## 6. What makes a good ADR (quality bar)

- Future-you can reconstruct the decision **from the ADR alone**,
  without chasing the ticket or the chat log.
- Names and versions are specific (`DbUp 5.0.37`, not "a migration
  tool").
- Rejected alternatives are described fairly — not strawmanned.
- Consequences are honest about what gets harder, not only what gets
  easier.
- The ADR is short. Long ADRs rot faster than short ones.

---

## 7. Checklist

- [ ] Filename is `YYYY-MM-DD_<slug>.md`.
- [ ] Status is set (usually `Accepted`).
- [ ] *Context* quotes the trigger (ticket, incident, requirement).
- [ ] *Decision* is one paragraph, specific, named, versioned.
- [ ] *Alternatives considered* lists at least one other option with
      pros, cons, and reason for rejection.
- [ ] *Consequences* is honest about negatives.
- [ ] *References* links to tickets, PRs, related ADRs.
- [ ] The ADR is linked from the code or doc that embodies it.
- [ ] The index table in `docs/decisions/README.md` has a new row.
