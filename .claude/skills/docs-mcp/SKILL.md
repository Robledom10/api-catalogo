---
name: docs-mcp
description: "Use when: documentando el MCP de un backend de Optiplant: creando o cambiando docs/mcp/README.md (datos del recurso, conexión, autorización, índice de tools, código, pruebas, auditoría y alta) o docs/mcp/<Feature>.md (el contrato de cada tool: nombre, scope, clase, anotaciones, descripción, parámetros, salida y errores), y siempre que se agrega, renombra o quita una tool, o cambia un scope, un parámetro, la salida o un código de error de negocio. Covers: las verdades con su porqué, el paso a paso, el contrato de los dos archivos, qué se copia del código tal cual, la regla del mismo PR (V11), cómo verificar que la documentación y el código coinciden, y los archivos de docs-platform como ejemplo. Trigger keywords: docs/mcp, documentación MCP, contrato de la tool, índice de tools, README del MCP, docs/mcp/README.md, Feature.md, descripción que ve el agente, errores de la tool, código de error, scope, URL canónica, metadata, prueba-mcp, alta del MCP."
---

# Documentación del MCP de un backend (`docs/mcp/`)

El MCP de un backend se documenta en dos clases de archivo:

- **`docs/mcp/README.md`:** el MCP como recurso (URL, emisor, scopes, cómo conectarse, autorización, índice de tools,
  pruebas y auditoría);
- **`docs/mcp/<Feature>.md`:** el contrato de las tools de una feature, como `docs/api/` para el REST.

**Ejemplo vivo:** `docs/mcp/README.md`, `Containers.md` y `Pages.md` de docs-platform
(`optiplant-workspace-back-docs-platform`). La forma es esa; los nombres de tipos del core salen de este skill y del
README de `Services/MCPService`.

## 1. Cuándo usarlo

En el **mismo PR** que:
- activa el MCP en el backend (crea `docs/mcp/README.md`);
- agrega, renombra o quita una tool;
- cambia su scope, su clase, sus anotaciones, su descripción, sus parámetros, su salida o sus códigos de error;
- cambia la regla de acceso, el destino de auditoría, la URL canónica o el registro (módulo, niveles).

## 2. Verdades (con su porqué)

| # | Verdad | Por qué |
|---|---|---|
| 1 | La documentación cambia en el mismo PR que el código (V11) | Un agente que construye sobre el MCP, o lo usa, lee esto: si va en otro PR, durante un tiempo el contrato publicado no es el real |
| 2 | Nombre, título, descripción de la tool y de cada parámetro, scope, códigos y mensajes de error se copian **tal cual** del código | El agente ve los del código. Si no coinciden, manda el código y la documentación está mal |
| 3 | Lo del core (token, auditoría, limpieza de contenido) se enlaza al README de `Services/MCPService`, no se copia | Una copia se desvía con la siguiente versión del core. Aquí va solo lo propio del backend: sus valores, su regla, su destino y sus tools |
| 4 | Renombrar o quitar una tool, o cambiar un código de error, es un cambio incompatible y se anota en «Cambios del contrato» de `docs/mcp/README.md` (fecha, tool, cambio; la sección se crea con el primero) | Las integraciones que la usan fallan sin aviso |
| 5 | Sin secretos ni datos reales en los ejemplos: ni tokens, ni correos, ni contenido real de documentos | El repositorio no es lugar para datos personales ni credenciales |
| 6 | En español, y los diagramas solo en Mermaid | Convención de la casa: un diagrama en texto o en imagen no se mantiene |

## 3. Paso a paso

1. **Al activar el MCP:** crear `docs/mcp/README.md` con las secciones de §4, en ese orden, con los valores de la
   sección `Mcp` y del alta en `oauth.recursos` de cada ambiente.
2. **Por cada feature con tools:** crear `docs/mcp/<Feature>.md` con la plantilla de §5.
3. **Por cada tool nueva o cambiada:** copiar del código `Name`, `Title`, `Description` y el `[Description]` de cada
   parámetro; anotar el scope, la clase (`[McpToolClass]`) y las anotaciones.
4. Escribir los parámetros con sus reglas (recortes, límites, paginación), la salida con un ejemplo sin datos reales y
   la tabla de errores con el código y el mensaje exactos de cada `BusinessRuleException` que puede salir.
5. Agregar o actualizar la fila de la tool en el índice (`## 5. Índice de tools` del README) y, si el contrato cambió de
   forma incompatible, la entrada de «Cambios del contrato».
6. Si cambiaron la URL canónica, los scopes, el módulo, la regla de acceso o el destino de auditoría: actualizar
   `## 1`, `## 3`, `## 8` y `## 9` del README.
7. Verificar (§7) y commitear en el mismo PR que el código.

## 4. Contrato de `docs/mcp/README.md`

Secciones, en este orden (el backend puede agregar las suyas al final):

| Sección | Contenido |
|---|---|
| `# MCP de <backend>` | Un párrafo: qué expone, con la identidad de la persona, sobre el servicio MCP del core. Enlaces a los ADR del backend sobre el MCP |
| `## 1. Datos del recurso` | Tabla `Dato \| Valor \| Configuración`: URL canónica por ambiente (`Mcp:Resource:CanonicalUrl`), emisor (`Mcp:Resource:Issuer`), metadata (`/.well-known/oauth-protected-resource/mcp`), scopes (`Mcp:Resource:Scopes`), nombre (`Mcp:Server:Name`), suite (`Mcp:Suite`) y módulo del registro (`id_aplicacion` o «ninguno»). Debajo, el JSON de la metadata de un ambiente |
| `## 2. Cómo conectar` | Claude web (conector con la URL canónica) y Claude Code (`claude mcp add --transport http <nombre> <url>` y `/mcp`) |
| `## 3. Autenticación y autorización` | Qué regla de acceso usa (`SuiteAccessRule`, extendida o propia con su ADR) y qué exige; la tabla de respuestas (401 con `resource_metadata`, 403 con su código de log, tool sin scope oculta y `-32600`); enlace al README del servicio para el resto |
| `## 4. Identidad del llamante` | Qué servicios leen `ICallerIdentity` y para qué (por ejemplo, el autor de una escritura). «Ninguna tool recibe `userId`» |
| `## 5. Índice de tools` | Tabla `Tool \| Scope \| Clase \| Qué hace \| Contrato`, con el enlace a `<Feature>.md`. Debajo, las reglas comunes a todas las tools del backend |
| `## 6. Código` | Tabla `Pieza \| Archivo`: `Program.cs` (las dos líneas), las clases `*McpTools`, la regla de acceso y el destino de auditoría propios, si los hay |
| `## 7. Pruebas` | El comando de `prueba-mcp.mjs`, sus variables y la tabla de chequeos `# \| Chequeo \| Necesita` |
| `## 8. Auditoría` | El destino (log por defecto, o el propio con su tabla) y qué guarda; enlace al README del servicio para las reglas del resumen |
| `## 9. Alta en el registro` | Los valores del alta por ambiente (`@uri`, `@prefijo`, `@nombre`, `@id_aplicacion`, `@niveles`) y el enlace a `alta-mcp.sql` del repo de SuiteAuth |

## 5. Contrato de `docs/mcp/<Feature>.md`

Un archivo por feature con tools, con el nombre de la feature (`Pages.md`, `Productos.md`):

````markdown
# MCP: <Feature>

> Tools del feature [<Feature>](../../Features/<Feature>/README.md): <para qué sirven>. Índice general y
> autenticación: [README.md](README.md).

## `<nombre_de_la_tool>`

<Qué hace, en una línea, y qué servicio llama (el mismo del endpoint REST N).>

| Dato | Valor |
|---|---|
| Nombre | `<nombre_de_la_tool>` |
| Título | <Title> |
| Scope | `<prefijo>:<nivel>` |
| Clase | `Read`, `Write` o `Destructive` (`[McpToolClass]`) |
| Anotaciones | `readOnlyHint: …`, `destructiveHint: …`, `idempotentHint: …`, `openWorldHint: …` |
| Código | [<Feature>McpTools.cs](../../Features/<Feature>/Controllers/<Feature>McpTools.cs) |

Descripción que ve el agente: «<Description, tal cual>.»

### Parámetros

La identidad de la persona sale del token: la tool no recibe ningún id de usuario.

| Parámetro | Tipo | Por omisión | Descripción |
|---|---|---|---|
| `<nombre>` | `<tipo>` | `<valor>` o — | <[Description] del parámetro, tal cual> |

Reglas: <recortes, límites, orden, paginación, cómo se ajustan los valores fuera de rango>.

### Contenido no confiable

<Solo si devuelve texto de documentos: qué campo va con delimitadores, qué textos se limpian sin delimitadores y la
marca `untrusted`.>

### Salida

```json
{ "<ejemplo realista, sin datos reales>": "…" }
```

<Notas de los campos: cuándo un campo es null, cómo se continúa.>

### Errores

Un error de negocio llega como resultado de la tool con `isError: true`, **sin** `structuredContent`, un único bloque de
texto con el JSON `{ "errorCode": "...", "message": "..." }` y `_meta` `{ "errorCode": "..." }`.

| Código | Cuándo | Mensaje |
|---|---|---|
| `<CODIGO>` | <condición> | <mensaje, tal cual> |

Cualquier otro fallo llega como el error genérico del SDK, sin detalles. Sin el scope `<prefijo>:<nivel>` la tool no
aparece en `tools/list`.
````

## 6. Anti-patrones

| Lo que se hace | Lo que pasa |
|---|---|
| La documentación en otro PR | Durante un tiempo el contrato publicado no es el real, y un agente construye sobre el viejo |
| La descripción redactada «mejor» que la del código | El agente ve la del código; la documentación promete otra cosa |
| Un código de error que no existe en el código, o uno del código que falta | El consumidor no sabe manejar el error real |
| Copiar las reglas del token o de la auditoría del core | Se desvían en la siguiente versión del core: se enlazan |
| Diagramas en texto o en imagen | Prohibido: solo Mermaid |
| Un token, un correo o un documento real en un ejemplo | Fuga de datos en el repositorio |
| Quitar o renombrar una tool sin anotarlo | Las integraciones que la usan fallan sin aviso |

## 7. Cómo verificar

```bash
# Las tools del código y las documentadas son las mismas (sin salida = coinciden)
diff <(grep -rhoE 'McpServerTool\(Name = "[a-z0-9_]+"' Features | grep -oE '"[a-z0-9_]+"' | tr -d '"' | sort) \
     <(grep -rhoE '^## `[a-z0-9_]+`' docs/mcp | tr -d '#` ' | sort)

# Cada tool del índice tiene su fila en docs/mcp/README.md
grep -n '^| `' docs/mcp/README.md
```

Además, contra el backend corriendo: `tools/list` (con `prueba-mcp.mjs` o el MCP Inspector) devuelve las descripciones y
las anotaciones que dice la documentación.

## 8. Skills relacionados

- `optiplant-mcp-tools`: cómo se escribe la tool que aquí se documenta.
- `optiplant-mcp`: la activación, la configuración y el alta que van en `docs/mcp/README.md`.
- `mermaid`: los diagramas.
- `docs-api`: el contrato del REST, hermano de `docs/mcp/<Feature>.md`.
