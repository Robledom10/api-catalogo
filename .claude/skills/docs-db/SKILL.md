---
name: docs-db
description: "Use when: adding a SQL migration, creating or altering a table, adding/removing a column or index, introducing a cross-table transaction, changing the DB provider, seeding reference data, or otherwise changing the database schema of this project. Covers: the docs/db/ folder contract (README, schema.dbml, use-cases, migrations/), the YYYYMMDD_NNN_<slug>.sql naming, the migration-file header, the append-only rule, cross-table transaction documentation, and DBML sync. Trigger keywords: migration, SQL, schema, table, column, index, constraint, foreign key, DBML, schema.dbml, docs/db, migrations, seed, alter, drop, cross-table transaction, atomicity."
---

# docs-db — Database documentation and migrations skill

This skill owns [docs/db/](../../../docs/db/) — the folder that
documents the database *shape and rationale* — and
[docs/db/migrations/](../../../docs/db/migrations/) — the append-only
history of SQL changes.

---

## 1. When this skill runs

Activate automatically on any of these events:

- A new migration is needed (new table, column, index, constraint,
  stored procedure, function, view, or reference-data seed).
- A cross-table transaction is introduced in any service.
- The DB provider changes (`Database:Provider` in `appsettings.json`).
- An existing table's business purpose changes.

---

## 2. Iron rules

1. **Append-only migrations.** Never edit a past migration. Add a new
   one that reverses or supersedes it. Past migrations have already
   run in production.
2. **One change per migration file.** Keep them atomic so rollback and
   cherry-pick remain possible.
3. **Migration + docs in the same commit.** A new SQL file always
   ships with updates to `docs/db/README.md` and `docs/db/schema.dbml`.
4. **Cross-table transactions are documented.** Any code path that
   writes to more than one table atomically must appear in
   `docs/db/README.md` §3 in the same commit.
5. **Destructive operations require an ADR.** Dropping a column,
   table, or data type; truncating data; data loss — any of these
   needs a matching entry in [docs/decisions/](../../../docs/decisions/)
   authorising the loss. See `docs-decisions`.

---

## 3. Migration file naming

```
YYYYMMDD_NNN_<slug>.sql
```

- `YYYYMMDD` — UTC date the migration was written.
- `NNN` — zero-padded ordinal within the day (`001`, `002`, …).
- `<slug>` — short snake_case summary.

Examples:

```
20260101_001_create_users_table.sql
20260101_002_add_email_unique_constraint.sql
20260115_001_add_orders_user_fk.sql
```

---

## 4. Migration file header (mandatory)

Every `.sql` file in `docs/db/migrations/` starts with this block:

```sql
-- =============================================================
-- Migration: 20260101_001_create_users_table.sql
-- Author:    <name or feature>
-- Date (UTC): 2026-01-01
-- Purpose:    Create the `users` table for the Auth feature.
-- Rollback:   DROP TABLE users;
-- Reruns:     NO — not guarded.
-- Related:    docs/db/README.md §1, Features/Auth/README.md
-- =============================================================
```

The header exists so future contributors understand **why** the
migration ran without chasing a ticket.

---

## 5. Keeping `docs/db/README.md` in sync

When a migration lands, update these sections of
[docs/db/README.md](../../../docs/db/README.md):

- **§1 Tables** — add/remove the row; update the purpose sentence.
- **§2 Relationships** — add/remove FKs; update the "why" column.
- **§3 Cross-table transactions** — if the change introduces or
  removes one, edit the table. Empty is allowed; missing is not.

The purpose sentence is **one sentence of business value**, not a
restatement of the column list. "Every human that can log into the
web app" beats "stores users".

---

## 6. Keeping `schema.dbml` in sync

[docs/db/schema.dbml](../../../docs/db/schema.dbml) is the canonical
ER diagram. Update it in the same commit as the migration. Follow
[DBML syntax](https://dbml.dbdiagram.io/docs/). Every table in the
DBML must have a `Note:` matching the purpose sentence in §1.

---

## 7. Cross-table transactions

Any service that opens a transaction touching more than one table
MUST be documented in `docs/db/README.md` §3 with:

- Tables touched and insertion order
- Why atomicity matters (what breaks if it isn't)
- Owner feature
- Isolation level if non-default

If the flow is non-trivial, add a **sequence diagram** via the
`mermaid` skill to `docs/db/use-cases.md` and link it from the
transaction entry.

---

## 8. When a schema decision needs an ADR

Open an ADR (via `docs-decisions`) whenever:

- You chose between two viable schema shapes.
- You chose a DB provider (SqlServer vs PostgreSql).
- You chose a migration runner (DbUp, Flyway, Roundhouse, raw sqlcmd).
- You introduced a denormalisation for performance.
- You authorised a destructive migration.
- You chose a non-default isolation level for a transaction.

The ADR is written automatically the moment the decision is taken —
do not wait to be asked.

---

## 9. Checklist before committing a schema change

- [ ] New `.sql` file exists under `docs/db/migrations/` with the
      correct `YYYYMMDD_NNN_<slug>.sql` name.
- [ ] The file starts with the mandatory header block.
- [ ] `docs/db/README.md` §1 and §2 reflect the change.
- [ ] If a cross-table transaction was added, §3 was updated.
- [ ] `docs/db/schema.dbml` matches the new schema.
- [ ] Every affected table has a one-sentence business purpose.
- [ ] Destructive operations are authorised by an ADR in
      [docs/decisions/](../../../docs/decisions/).
- [ ] No secrets or connection strings inside the SQL file.
- [ ] Code that uses the new shape goes through
      `IDatabaseContextFactory` with parameterised queries (see
      `optiplant-context` and `optiplant-security`).
