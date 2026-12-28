---
name: mermaid
description: "Use ALWAYS and WITHOUT EXCEPTION whenever a diagram is needed anywhere in this project — architecture, sequence, component, state, class, ER, flow, C4, Gantt, or user journey. Mermaid is MANDATORY for every diagram in every .md file. Plain-text diagrams, ASCII art, text-based boxes/arrows, and screenshot diagrams are STRICTLY PROHIBITED — if it looks like a diagram but isn't a Mermaid code block, it must be replaced. The mermaid skill is the single authorised way to produce diagrams. Covers: chart-type decision table, Mermaid syntax essentials for every supported type, styling conventions (colours, arrows, notes), embedding rules (where the diagram file or code block lives), and how other docs-* skills should invoke this one. Trigger keywords: diagram, mermaid, flowchart, sequence diagram, class diagram, ER diagram, state diagram, C4, component diagram, architecture diagram, graphLR, graphTD, sequenceDiagram, classDiagram, erDiagram, stateDiagram, journey, gantt."
---

# mermaid — Project diagram authority

**The `mermaid` skill is the ONLY authorised way to produce a diagram
in this project. No exceptions.**

## PROHIBITED (reject immediately, replace with Mermaid)

- ASCII art boxes, pipes, dashes, or arrows used as a diagram.
- Plain-text structural descriptions pretending to be a diagram.
- Hand-drawn diagrams or photos of whiteboards.
- Screenshots of diagrams pasted into docs.
- One-off embedded SVG or PNG without a `.mmd` source file.
- Any Mermaid code generated inline by a skill other than `mermaid`.

If you encounter any of these in a file you are editing, **replace them
with a proper Mermaid code block** in the same commit — do not leave
prohibited diagrams alongside new content.

Every diagram in every `.md` file in this project must be a fenced
code block starting with ` ```mermaid `.

Other skills (`docs-api`, `docs-db`, `docs-requirements`,
`docs-decisions`) must invoke this skill whenever they need a diagram.
They must not generate Mermaid code inline from their own knowledge.

---

## 1. Why Mermaid, why one skill

- **Diffable.** Mermaid is text. Git history works.
- **Renders everywhere.** GitHub, VS Code, dbdiagram viewers, most
  Markdown renderers.
- **One voice.** With a single skill responsible for every diagram,
  colours, arrows, and notation stay consistent even when ten
  different contributors touch ten different docs.

---

## 2. Pick the right chart type

| Situation                                                   | Chart type             | Mermaid keyword    |
|-------------------------------------------------------------|------------------------|--------------------|
| Request flows through services / middlewares                | Sequence diagram       | `sequenceDiagram`  |
| Business process branching on conditions                    | Flowchart              | `flowchart TD`     |
| Status machine (order, job, ticket)                         | State diagram          | `stateDiagram-v2`  |
| Domain model, DTO hierarchy, inheritance                    | Class diagram          | `classDiagram`     |
| DB schema, tables, FKs                                      | ER diagram             | `erDiagram`        |
| System context, containers, components                      | C4 (via flowchart)     | `flowchart LR` + C4 conventions |
| Ordered timeline of tasks                                   | Gantt                  | `gantt`            |
| End-to-end customer experience                              | User journey           | `journey`          |

For **database diagrams** prefer the project's canonical
[`docs/db/schema.dbml`](../../../docs/db/schema.dbml) (DBML) over
Mermaid ER — DBML is the source of truth. Use `erDiagram` only when you
need a tiny slice to illustrate a specific use case.

---

## 3. Styling conventions

Keep the style uniform across the project.

### 3.1 Arrows

| Meaning                              | Mermaid syntax           |
|--------------------------------------|--------------------------|
| Synchronous call                     | `A->>B: call`            |
| Asynchronous call (fire-and-forget)  | `A-)B: emit`             |
| Response                             | `B-->>A: reply`          |
| Self-call                            | `A->>A: internal`        |

### 3.2 Colours (flowchart / component)

Prefer **no explicit colours** in most diagrams. When colours help
readability, use only these four classes and reuse them everywhere:

```mermaid
classDef core      fill:#0b5394,stroke:#0b5394,color:#ffffff;
classDef feature   fill:#1155cc,stroke:#0b5394,color:#ffffff;
classDef external  fill:#999999,stroke:#666666,color:#ffffff;
classDef data      fill:#6aa84f,stroke:#38761d,color:#ffffff;
```

- `core` — anything from the `Optiplant.Core` framework.
- `feature` — a `Features/<Name>/` slice of this project.
- `external` — third-party systems (S3, Redis, SMTP, external APIs).
- `data` — databases, caches, buckets.

### 3.3 Notes and legends

- Use `note over X: <text>` sparingly — only when the note is the
  whole point.
- Always include a legend if a diagram uses more than two colours.
- Label arrows. Unlabeled arrows are noise.

---

## 4. Where the diagram code lives

- **Inline code block** inside a Markdown file when the diagram is
  small (≤30 lines) and belongs to exactly one doc. This is the
  default.
- **Separate `.mmd` file** next to the Markdown when the diagram is
  large or reused. The Markdown file links to it and embeds a
  rendered image when GitHub rendering is insufficient.

Never paste rendered SVG or PNG into the repo unless the file comes
from a `.mmd` source that also lives in the repo.

---

## 5. Minimum examples per type

### 5.1 Sequence — a Diagnostico request

```mermaid
sequenceDiagram
    autonumber
    participant C as Caller
    participant F as UserAuthFilter
    participant S as DiagnosticoService
    participant D as Database

    C->>F: GET /Diagnostico (JWT)
    F->>F: validate token + userApplication
    F->>S: ActionExecuting
    S->>D: SELECT @@VERSION
    D-->>S: rows
    S-->>F: Results.Ok(DiagnosticoResponse)
    F-->>C: 200 Response<T>
```

### 5.2 Flowchart — feature bootstrap

```mermaid
flowchart TD
    A[Program.cs] --> B[AddOptiplantCoreWithUrls]
    A --> C[AddCustomServices]
    C --> D[AddHealthFeature]
    C --> E[AddDiagnosticoFeature]
    A --> F[UseOptiplantCore]
```

### 5.3 State — generic job status

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Running : start
    Running --> Succeeded : ok
    Running --> Failed : error
    Failed --> Pending : retry
    Succeeded --> [*]
    Failed --> [*]
```

### 5.4 ER — slice of the schema

```mermaid
erDiagram
    USERS ||--o{ ORDERS : places
    ORDERS ||--|{ ORDER_ITEMS : contains
    ORDER_ITEMS }o--|| PRODUCTS : refers
```

### 5.5 C4-ish component diagram

```mermaid
flowchart LR
    subgraph Client
      UI[Web App]
    end
    subgraph Backend[semillero_catalogo_api]
      API[Controllers]
      SVC[Feature Services]
    end
    subgraph Infra
      DB[(SQL Server)]
      R[(Redis)]
      S3[(S3)]
    end
    UI -->|HTTPS + JWT| API
    API --> SVC
    SVC --> DB
    SVC --> R
    SVC --> S3

    classDef core fill:#0b5394,stroke:#0b5394,color:#fff;
    classDef data fill:#6aa84f,stroke:#38761d,color:#fff;
    class API,SVC core;
    class DB,R,S3 data;
```

---

## 6. How other skills invoke `mermaid`

When `docs-api`, `docs-db`, `docs-requirements`, or `docs-decisions`
needs a diagram, they must **not** generate Mermaid code inline. They
call this skill with:

- **Purpose** — what the diagram illustrates.
- **Chart type** — from section 2, or "you pick" if unsure.
- **Actors / nodes** — exact names to use.
- **Flow** — the steps, in order, in prose.

The `mermaid` skill returns the Mermaid code block ready to embed.

---

## 7. Checklist

- [ ] The chart type matches section 2.
- [ ] Arrows follow the conventions in §3.1.
- [ ] Colours, if any, are the four classes from §3.2.
- [ ] Every arrow has a label.
- [ ] The diagram is under 30 lines or lives in its own `.mmd` file.
- [ ] The diagram renders on GitHub (test it).
- [ ] No hand-drawn, screenshot, or pasted SVG anywhere in the repo.
