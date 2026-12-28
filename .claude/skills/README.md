# Optiplant.Core — Catálogo de Skills

Este directorio contiene las **skills** que guían a cualquier agente de IA (Claude Code, GitHub Copilot, etc.) para contribuir al NuGet `Optiplant.Core` siguiendo las reglas del equipo.

Cada skill es un `SKILL.md` con frontmatter (`name`, `description`) que el harness carga automáticamente. Las skills se activan por **trigger keywords** listados en su descripción y entregan: reglas imperativas, API surface, ejemplos ✅/❌, anti-patrones y un checklist accionable.

El catálogo está **espejado** en `.github/skills/` para que GitHub Copilot pueda consumirlo. Cualquier edición debe aplicarse en **ambas ubicaciones** (el archivo es idéntico byte a byte).

---

## Cómo se organizan

| Grupo | Pregunta que resuelve | Skills |
|---|---|---|
| **Fundacionales** | *¿Qué reglas globales aplican a todo lo que escribo?* | `optiplant-security`, `optiplant-di-registration`, `optiplant-folder-decision`, `optiplant-extensions`, `optiplant-nuget-api` |
| **Servicios** | *Estoy tocando el servicio X — ¿cuál es su API y sus reglas?* | `optiplant-auth`, `optiplant-email`, `optiplant-response`, `optiplant-redis`, `optiplant-s3`, `optiplant-websocket`, `optiplant-mcp`, `optiplant-mcp-tools` |
| **Datos** | *Necesito hablar con la BD.* | `optiplant-context`, `optiplant-helpers` |
| **Pipeline HTTP** | *Estoy interceptando requests o acciones MVC.* | `optiplant-middlewares`, `optiplant-filters`, `optiplant-attributes` |
| **Contratos públicos** | *Estoy definiendo o cambiando tipos expuestos.* | `optiplant-models`, `optiplant-exceptions`, `optiplant-nuget-api` |
| **Transversales de código** | *Aplican a cualquier archivo C#.* | `optiplant-logging`, `optiplant-async`, `optiplant-sonar`, `quality-gates-sonarqube` |
| **Documentación automática** ⭐ | *Mantengo `docs/` al día sin que me lo pidan.* | `docs-api`, `docs-db`, `docs-requirements`, `docs-decisions`, `docs-mcp`, `mermaid` |

---

## Índice alfabético

| Skill | Idioma | Cuándo dispara |
|---|---|---|
| [optiplant-async](optiplant-async/SKILL.md) | EN | async/await, `Task`, `.Result`, `CancellationToken`, deadlock |
| [optiplant-attributes](optiplant-attributes/SKILL.md) | EN | crear/consumir atributos marker (`[SkipUserAuth]`, `[ColumnName]`, etc.) |
| [optiplant-auth](optiplant-auth/SKILL.md) | ES | JWT, login, `IJwtService`, `UserAuthFilter`, `[SkipUserAuth]` |
| [optiplant-context](optiplant-context/SKILL.md) | EN | acceso a BD, `IDatabaseContext`, `IDatabaseContextFactory`, transacciones |
| [optiplant-di-registration](optiplant-di-registration/SKILL.md) | EN | registrar servicio, elegir lifetime, `IOptions<T>` |
| [optiplant-email](optiplant-email/SKILL.md) | ES | envío de correos, `IEmailError`, notificación de excepciones |
| [optiplant-exceptions](optiplant-exceptions/SKILL.md) | ES | `AppException`, lanzar/atrapar excepciones de dominio |
| [optiplant-extensions](optiplant-extensions/SKILL.md) | EN | crear `Add<Feature>`/`Use<Feature>`, pipeline de middlewares |
| [optiplant-filters](optiplant-filters/SKILL.md) | EN | `IAsyncActionFilter`, `UserAuthFilter`, filter vs middleware |
| [optiplant-folder-decision](optiplant-folder-decision/SKILL.md) | EN | *"¿dónde va este archivo nuevo?"* |
| [optiplant-helpers](optiplant-helpers/SKILL.md) | EN | `DbExecutor`, bulk inserts, temp tables, `DtoMapper` |
| [optiplant-logging](optiplant-logging/SKILL.md) | EN | `ILogger<T>`, structured logging, qué NO loguear |
| [optiplant-mcp](optiplant-mcp/SKILL.md) | ES | activar el MCP, sección `Mcp`, alta en la Suite, `AddModelContextProtocolFeature`, 401/403 en `/mcp` |
| [optiplant-mcp-tools](optiplant-mcp-tools/SKILL.md) | ES | escribir una tool MCP, `[McpServerTool]`, `[McpToolClass]`, scope, errores de negocio |
| [optiplant-sonar](optiplant-sonar/SKILL.md) | ES | reglas de Sonar que rechazan un PR (S3776, S3358, S108, S3011, S6667, S107, CA1873, SYSLIB1045…), cómo suprimir y cómo verlo en local |
| [optiplant-middlewares](optiplant-middlewares/SKILL.md) | EN | crear/editar middleware, orden del pipeline |
| [optiplant-models](optiplant-models/SKILL.md) | EN | DTOs, enums, modelos públicos del NuGet |
| [optiplant-nuget-api](optiplant-nuget-api/SKILL.md) | EN | cambiar API pública, `[Obsolete]`, breaking changes |
| [optiplant-redis](optiplant-redis/SKILL.md) | EN | cache, `IRedisCacheStore`, `KeyGenerator` |
| [optiplant-response](optiplant-response/SKILL.md) | ES | `IResponseBuilder`, envelope `Response<T>`, respuestas HTTP |
| [optiplant-s3](optiplant-s3/SKILL.md) | EN | S3 / MinIO / OVH, `IS3FileService`, presigned URLs |
| [quality-gates-sonarqube](quality-gates-sonarqube/SKILL.md) | ES | estándar completo del perfil SonarQubeQAS (753 reglas JS/TS, C#, CSS), umbrales, claves `Sxxxx`, checklist de autorevisión |
| [optiplant-security](optiplant-security/SKILL.md) ⭐ | ES | SQL injection, secretos, PII, `throw ex`, auth por defecto |
| [optiplant-websocket](optiplant-websocket/SKILL.md) | EN | realtime, `IWebSocketService`, handlers, grupos |
| [docs-api](docs-api/SKILL.md) | EN | nuevo/editado `*Controller.cs`, endpoint, DTO, auth attribute → `docs/api/<Feature>.md` |
| [docs-db](docs-db/SKILL.md) | EN | migración SQL, cambio de tabla/FK/índice, transacción cross-table → `docs/db/` + `schema.dbml` |
| [docs-decisions](docs-decisions/SKILL.md) ⭐ | EN | **se dispara SOLA** al detectar una decisión arquitectónica → ADR en `docs/decisions/` |
| [docs-mcp](docs-mcp/SKILL.md) | ES | tool, scope o error MCP nuevo o cambiado → `docs/mcp/README.md` y `docs/mcp/<Feature>.md` |
| [docs-requirements](docs-requirements/SKILL.md) | EN | requerimiento grande, caso de uso, alcance de feature → `docs/project/requirements/<slug>.md` |
| [mermaid](mermaid/SKILL.md) ⭐ | EN | único camino autorizado para generar cualquier diagrama del proyecto |

⭐ = skill crítica de seguridad. Debe aplicarse a cualquier código que toque datos, secretos, logs o autenticación.

---

## Flujo recomendado para una tarea nueva

1. **Empezá por `optiplant-folder-decision`** si estás creando un archivo — te dice dónde va.
2. **Consultá `optiplant-security`** si tu tarea toca BD, auth, logs o secretos — es bloqueante.
3. **Abrí la skill del área específica** (ej. `optiplant-auth` si estás tocando login).
4. **Cruzá con las transversales** (`optiplant-logging`, `optiplant-async`) antes de escribir código.
5. **Verificá con `optiplant-nuget-api`** si estás tocando algo `public`.
6. **Ejecutá el checklist** de cada skill relevante antes del commit.

---

## Agregar una skill nueva

1. Crear `.claude/skills/<nombre>/SKILL.md` con frontmatter `name` + `description`.
2. Seguir el template observado en las skills existentes (secciones 1–9).
3. Espejar a `.github/skills/<nombre>/SKILL.md` — archivo idéntico.
4. Agregar una fila a la tabla de este README.
5. Agregar una fila a la sección *Available Skills* de `.github/copilot-instructions.md`.
6. Abrir PR a `01_DESARROLLO`.

**Principio:** cada skill debe ser **accionable** — reglas imperativas + ejemplos ✅/❌ + checklist. Si una skill no puede mostrarle a la IA exactamente qué escribir o qué no escribir, necesita más ejemplos.

---

> Mantener este catálogo alineado con el código es parte del *definition of done* de cualquier cambio en `Optiplant.Core`. Una regla sin skill es una regla que el próximo agente va a ignorar.
