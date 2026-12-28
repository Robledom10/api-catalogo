# Decisiones de arquitectura (ADR)

Esta carpeta es la **memoria de las decisiones** del proyecto. Cada vez que se elige entre dos caminos posibles, se
rompe una convención de la plantilla o se acepta una restricción, queda escrito aquí **por qué** se decidió así.

ADR significa *Architecture Decision Record*: registro de una decisión de arquitectura.

---

## Cuándo se escribe un ADR

Se escribe cuando:

- se elige entre dos o más opciones viables (librerías, patrones, infraestructura);
- se rompe a propósito una convención de la plantilla;
- se acepta una restricción que el resto del código debe respetar;
- se deja una decisión para después, a conciencia.

No se escribe para corregir un error, para cambios cosméticos ni para algo que ya está en el `CLAUDE.md`.

---

## Nombre del archivo

```
AAAA-MM-DD_<tema-en-minusculas>.md
```

Por ejemplo: `2026-12-27_swarm-en-docker-desktop.md`.

---

## Estructura de cada ADR

```md
# ADR: <título en una línea>

- **Estado:** Propuesta | Aceptada | Reemplazada por <enlace> | Obsoleta
- **Fecha:** AAAA-MM-DD
- **Decidido por:** nombre o rol
- **Etiquetas:** área, feature, infraestructura

## Contexto
Qué situación obligó a decidir y qué restricciones había.

## Decisión
La opción elegida, con nombres, versiones y números concretos.

## Alternativas consideradas
Cada opción descartada, con sus puntos a favor, en contra y por qué se descartó.

## Consecuencias
Qué se vuelve más fácil, qué se vuelve más difícil y qué queda pendiente.

## Referencias
Enlaces a archivos, documentos u otros ADR relacionados.
```

---

## Índice

| Fecha | ADR | Estado | Área |
|---|---|---|---|
| 2026-12-22 | [Patrón State del ciclo de vida del producto dentro de `Models/`](2026-12-22_lifecycle-state-pattern-in-models.md) | Aceptada | feature, ciclo de vida, dominio |
| 2026-12-27 | [Docker Swarm sobre Docker Desktop](2026-12-27_swarm-en-docker-desktop.md) | Aceptada | infraestructura, docker, swarm |
| 2026-12-27 | [La base de datos queda fuera del stack de Swarm](2026-12-27_base-de-datos-fuera-del-stack.md) | Aceptada | infraestructura, docker, swarm, base de datos |
| 2026-12-28 | [No agregar búsqueda ni lista de productos sin traducción](2026-12-28_no-agregar-busqueda-ni-lista-sin-traduccion.md) | Aceptada | alcance, api, catálogo |

---

## Reglas

1. **Un ADR no se reescribe.** Se puede cambiar su *Estado* o agregar notas posteriores, pero no se cambia lo que dice
   su *Contexto*, su *Decisión* ni sus *Alternativas*. Si la situación cambia, se escribe un ADR nuevo que reemplaza
   al anterior.
2. **Se enlaza desde donde se usa**: el README principal, los README de cada feature y los demás documentos.
