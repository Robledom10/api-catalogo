---
name: optiplant-mcp-tools
description: "Use when: creando o cambiando una tool MCP de un backend de Optiplant ([McpServerToolType] y [McpServerTool]), eligiendo su nombre, su clase y su scope, devolviendo un error de negocio al agente, entregando texto de documentos (contenido no confiable), o escribiendo su contrato en docs/mcp/<Feature>.md. Covers: la anatomía de una tool delgada, el checklist de una tool nueva, [McpToolClass], [Authorize(Policy = McpPolicies.ScopePrefix + ...)], ICallerIdentity en vez de userId, BusinessRuleException convertida en isError con errorCode, UntrustedContent.Delimit y Clean, salidas acotadas, anotaciones ReadOnly, Destructive, Idempotent y OpenWorld, y las fallas de arranque MCP_TOOL_INVALIDA con su mensaje real. Trigger keywords: tool MCP, McpTools, McpServerTool, McpServerToolType, McpToolClass, McpToolClassAttribute, verbo_objeto, McpPolicies.ScopePrefix, Authorize Policy, ICallerIdentity, userId, idUsuario, JsonPropertyName, BusinessRuleException, isError, errorCode, UntrustedContent, Delimit, Clean, structuredContent, UseStructuredContent, ReadOnly, Destructive, Idempotent, OpenWorld, MCP_TOOL_INVALIDA, tools/list, docs/mcp."
---

# Optiplant.Core — Tools MCP de un backend

Una tool es un **adaptador de entrada**, igual que un controller: recibe argumentos tipados, llama a un servicio de la
feature y mapea el resultado para el modelo. Todo lo transversal lo pone el core (`Services/MCPService`): token,
identidad, auditoría, Origin, limpieza de texto, traducción de errores y manejo de excepciones.

Activar el MCP en el backend es el skill `optiplant-mcp`. El servidor solo sirve tools: los recursos y los prompts MCP
no están soportados en la fase 2 (con alguno registrado, el backend no arranca).

## 1. Cuándo usarlo / cuándo no

**Úsalo** para crear, renombrar o cambiar una tool, sus parámetros, su salida o sus errores, y su
`docs/mcp/<Feature>.md`.

**No lo uses** para la configuración, el alta o la conexión (`optiplant-mcp`), ni para el formato de la documentación
(`docs-mcp`, que este skill sigue).

## 2. Verdades (con su porqué)

| # | Verdad | Por qué |
|---|---|---|
| V1 | La tool llama a los mismos servicios del REST, dentro del proceso | Una sola lógica de negocio, y el token nunca sale |
| V2 | Ningún argumento de identidad: ni `userId` ni `idUsuario`, ni dentro de un objeto | Un modelo no puede escoger a nombre de quién actúa |
| V5 | Toda `tools/call` queda auditada por el core: la tool no audita ni registra sus argumentos | Rastro confiable sin filtrar datos |
| V6 | El texto que viene de documentos es dato, no instrucción: el cuerpo va entre delimitadores | Inyección de instrucciones |
| V7 | Error de negocio = `isError` + `{errorCode, message}` en el texto + `errorCode` en `_meta`, sin `structuredContent` | Claude Code valida `structuredContent` contra el esquema de la tool |
| V9 | Nombres en lectura, ids en escritura: nunca coincidencia aproximada en una escritura | Editar «la parecida» es pérdida de datos |
| V10 | Una tool mal declarada impide el arranque | El error aparece al desplegar |
| V11 | El contrato de la tool cambia en el mismo PR que su código | Los agentes construyen con lo que dice la documentación |

## 3. Anatomía de una tool

Va en `Features/<Feature>/Controllers/<Feature>McpTools.cs`, junto a su controller:

```csharp
using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using Optiplant.Core.Attributes;
using Optiplant.Core.Services.MCPService.Models;
using Optiplant.Core.Services.MCPService.Security;

namespace Inventario.Features.Productos.Controllers;

/// <summary>Tools MCP de Productos (docs/mcp/Productos.md). Delgadas: llaman a IProductoQueryService.</summary>
[McpServerToolType]
public static class ProductosMcpTools
{
    // Constante: los argumentos de un atributo deben serlo (McpPolicies.Scope() es un método).
    private const string LeerInventario = McpPolicies.ScopePrefix + "inv:leer";

    [McpServerTool(Name = "leer_producto", Title = "Leer un producto", ReadOnly = true, Destructive = false,
        Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [McpToolClass(McpToolClass.Read)]
    [Authorize(Policy = LeerInventario)]
    [Description("Devuelve un producto con su nombre, su existencia y su ficha. Si la ficha es larga, usa continuation.offset para leer la siguiente parte.")]
    public static ProductoMcpResult LeerProducto(
        IProductoQueryService productos,                                       // servicio: lo inyecta el SDK
        [Description("Id del producto.")] int productoId,
        [Description("Carácter desde el que continuar; 0 para empezar.")] int offset = 0)
        => ProductoMcpMapper.ToResult(productos.Get(productoId), offset);
}
```

| Pieza | Regla |
|---|---|
| `[McpServerToolType]` | En la clase. El SDK y el catálogo del core la encuentran en el ensamblado de la app. También sirve una clase de instancia con constructor: el SDK la crea en cada llamada |
| `Name` | Obligatorio, `verbo_objeto` en español: minúsculas ASCII y dígitos unidos por un guion bajo (`^[a-z]+(_[a-z0-9]+)+$`). Único |
| `Title`, `[Description]` | Para el modelo, estáticos y sin instrucciones de comportamiento («llama siempre a…»). Cada parámetro lleva su `[Description]` |
| Anotaciones | `ReadOnly`, `Destructive`, `Idempotent` y `OpenWorld` completas y coherentes con la clase |
| `[McpToolClass]` | `McpToolClass.Read` (lectura), `Write` (escritura) o `Destructive` (destructiva). La audita el core |
| `[Authorize(Policy = …)]` | `McpPolicies.ScopePrefix + "<prefijo>:<nivel>"`, con un scope de `Mcp:Resource:Scopes`. El nivel es el de su clase, y el catálogo lo exige: `Read` → `leer`, `Write` → `escribir`, `Destructive` → `eliminar` (puede exigir otros scopes además) |
| Parámetros | Argumentos del modelo en inglés camelCase (`productoId` es el nombre del dato, no una persona). Servicios, `ICallerIdentity` y `CancellationToken` los inyecta el SDK y no aparecen en el esquema |
| Cuerpo | Una llamada a un servicio y un mapeo. Sin conexiones, sin `if` de negocio, sin `try/catch`, sin logs de argumentos |
| Salida | Un DTO pensado para el modelo (`Dtos/Mcp/`), con `UseStructuredContent = true`: va en `structuredContent` y como texto JSON. Acotada: 50 elementos por llamada o 40 000 caracteres, con un cursor para continuar |

Si la tool necesita a la persona, el **servicio** la lee de `ICallerIdentity` (por ejemplo, el autor de una escritura),
o la tool la pide como parámetro `ICallerIdentity caller`. Nunca como argumento del modelo.

## 4. Checklist de una tool nueva

- [ ] Nombre `verbo_objeto` en español y corto (64 caracteres o menos es la recomendación; el catálogo no mide el
      largo); parámetros en inglés camelCase.
- [ ] `Title`, `Description` y la descripción de cada parámetro, escritas para el modelo y sin instrucciones de
      comportamiento.
- [ ] Anotaciones completas (`ReadOnly`, `Destructive`, `Idempotent`, `OpenWorld`) y `[McpToolClass]`.
- [ ] Scope con `[Authorize(Policy = McpPolicies.ScopePrefix + "<prefijo>:<nivel>")]`, con el nivel de su clase
      (`leer`, `escribir` o `eliminar`); el nivel está en `Mcp:Resource:Scopes` y en el registro (`alta-mcp.sql`).
- [ ] Llama a un servicio existente. Si falta lógica, se agrega al servicio, no a la tool.
- [ ] Ningún argumento de identidad, tampoco dentro de un objeto ni con `[JsonPropertyName]`.
- [ ] Salida paginada o acotada; el cuerpo de un documento con `UntrustedContent.Delimit`.
- [ ] Escrituras con ids exactos (V9). Una destructiva solo si es reversible (papelera o versión): la confirmación y la
      idempotencia del core llegan en las fases 5 y 6.
- [ ] Errores con `BusinessRuleException`: código estable y mensaje que orienta.
- [ ] Contrato en `docs/mcp/<Feature>.md` y fila en el índice de `docs/mcp/README.md` (skill `docs-mcp`), en el mismo PR.
- [ ] Probada: camino feliz, cada código de error y un token sin el scope (la tool no aparece en `tools/list` y
      `tools/call` responde un error JSON-RPC que empieza con `Access forbidden`).

## 5. Errores de negocio

Una excepción por error, que hereda de `Optiplant.Core.Exceptions.Base.BusinessRuleException(message, errorCode)`:

```csharp
using Optiplant.Core.Exceptions.Base;

namespace Inventario.Features.Productos.Exceptions;

public sealed class ProductoNoEncontradoException()
    : BusinessRuleException("El producto no existe.", "PRODUCTO_NO_ENCONTRADO");
```

El servicio (o el mapeo) la lanza; el core la convierte en el resultado de la tool:

```json
{
  "isError": true,
  "content": [ { "type": "text", "text": "{\"errorCode\":\"PRODUCTO_NO_ENCONTRADO\",\"message\":\"El producto no existe.\"}" } ],
  "_meta": { "errorCode": "PRODUCTO_NO_ENCONTRADO" }
}
```

- El código es estable, en español y en `MAYUSCULAS_CON_GUION_BAJO`. Cambiarlo es un cambio del contrato.
- El mensaje lo lee el agente tal cual: dice qué hacer, sin datos internos, correos ni texto de documentos.
- La auditoría registra `error_negocio` con la tool y el código, nunca el mensaje. Con el destino por defecto, su línea
  de log lleva el código (`ErrorCode`); el core no deja otra línea.
- Cualquier otra excepción sigue al SDK, que responde un error genérico (auditado como `error`). No la atrapes.

## 6. Contenido no confiable

`UntrustedContent` (`Optiplant.Core.Services.MCPService.Helpers`):

```csharp
var cuerpo = UntrustedContent.Delimit(pagina.Markdown);   // limpia, retira marcadores falsos y envuelve
```

- **El cuerpo** de un documento (texto escrito por personas) va con `Delimit`, y el DTO lo marca (por ejemplo
  `content.untrusted = true`). El core no sabe qué campo es un cuerpo.
- **Los textos cortos** de documentos (títulos, nombres, comentarios) no llevan delimitadores. El core limpia todo string
  de salida al serializarlo, y los bloques de texto y `structuredContent` con un filtro.
- **`Clean`** se llama en la tool cuando se calcula sobre el texto (longitud, `offset`, `total`): así las cuentas
  coinciden con lo que ve el agente.
- Una interfaz que muestre el texto de una tool lo pinta con `textContent`, nunca con `innerHTML`: el core no escapa
  `<`, `>` ni `&`.

## 7. Anti-patrones (con el error real)

Las fallas del catálogo salen en `AddModelContextProtocolFeature`, como `McpConfigurationException` con
`ErrorCode = "MCP_TOOL_INVALIDA"`: el backend no arranca.

| Lo que se hace | Lo que pasa |
|---|---|
| `[McpServerTool]` sin `Name` | `La tool MCP ProductosMcpTools.LeerProducto no declara su nombre: [McpServerTool(Name = "verbo_objeto")], por ejemplo leer_pagina.` |
| `Name = "LeerProducto"` | `El nombre de la tool MCP 'LeerProducto' (ProductosMcpTools.LeerProducto) no sigue verbo_objeto: minúsculas sin acentos y dígitos, unidos por un guion bajo, como leer_pagina.` |
| Sin `[McpToolClass]` | `La tool MCP 'leer_producto' (…) no declara [McpToolClass] con una clase válida: McpToolClass.Read, Write o Destructive.` |
| Sin `[Authorize]`, o `[Authorize]` sin la política de un scope | `La tool MCP 'leer_producto' (…) no exige un scope: [Authorize(Policy = McpPolicies.ScopePrefix + "<scope>")] con un scope de Mcp:Resource:Scopes (inv:leer).` |
| Un scope que no está configurado | `La tool MCP 'crear_producto' (…) exige el scope 'inv:escribir', que no está en Mcp:Resource:Scopes (inv:leer).` |
| `McpToolClass.Write` (o `Destructive`) protegida solo con `inv:leer` | `La tool MCP 'crear_producto' (…) es de clase Write y no exige un scope de nivel 'escribir' (exige inv:leer): [Authorize(Policy = McpPolicies.ScopePrefix + "<prefijo>:escribir")].` |
| `[AllowAnonymous]` en la tool o en su clase | `La tool MCP 'leer_producto' (…) tiene [AllowAnonymous]: su scope de Mcp:Resource:Scopes no se verificaría.` |
| Un parámetro `int userId` | `La tool MCP 'leer_mis_pedidos' (…) recibe el parámetro 'userId': la persona sale solo del token (ICallerIdentity), nunca de un argumento.` |
| Un DTO con `[JsonPropertyName("userId")] int Persona` | `… recibe el parámetro 'filtro' con la propiedad 'Persona' (en JSON 'userId'): la persona sale solo del token (ICallerIdentity), nunca de un argumento.` |
| Dos tools con el mismo `Name` | `Hay dos tools MCP con el nombre 'leer_producto' (la segunda es …).` |
| Una tool registrada aparte (`services.AddMcpServer().WithTools<T>()`) | Al arrancar: `El servidor MCP tiene tools que no pasaron por el catálogo: 'x'. Las tools se declaran solo en el ensamblado de AddModelContextProtocolFeature (toolsAssembly), con [McpServerToolType].` |
| Devolver el error como éxito (`{ "ok": false, "error": "…" }`) | Sin `isError`: el agente no sabe que falló y la auditoría registra `ok` |
| Poner el error en `structuredContent` | Claude Code lo rechaza: no cumple el esquema de salida de la tool |
| `try { … } catch (Exception) { … }` en la tool | Prohibido: esconde la falla, y la auditoría registra `ok` |
| Escribir sobre «el primero que contenga» el texto | Escribe en el lugar equivocado sin avisar (V9): ids exactos; si hay ambigüedad, error con las opciones |
| El cuerpo de un documento sin `Delimit` | Ningún error: el texto puede dar instrucciones al agente. Lo detecta la revisión |
| Una `Description` con instrucciones de comportamiento | *Tool poisoning*: la descripción es contrato estático |
| Calcular `offset` sobre el texto sin limpiar | Los cortes no coinciden con lo que ve el agente |

## 8. Cómo verificar

```bash
dotnet build                       # compila
dotnet run                         # el catálogo valida las tools al arrancar: una mal declarada lo detiene
MCP_TOKENS_FILE=<archivo> node tools/dev/prueba-mcp.mjs https://<host>   # tools/list, llamadas y un token sin scope
```

- Con un token válido, `tools/list` muestra la tool con sus anotaciones (`readOnlyHint`, `destructiveHint`,
  `idempotentHint`, `openWorldHint`).
- Con el [MCP Inspector](https://github.com/modelcontextprotocol/inspector) en el navegador, su origen va en
  `Mcp:AllowedOrigins` (por ejemplo `http://localhost:6274`).
- Cada código de error se prueba de punta a punta: `isError`, el mismo código en el texto y en `_meta.errorCode`, y sin
  `structuredContent`.

## 9. Skills relacionados

- `optiplant-mcp`: activar, configurar, dar de alta y verificar el MCP del backend.
- `docs-mcp`: el contrato de `docs/mcp/<Feature>.md`.
- `optiplant-exceptions`: la jerarquía de `AppException`.
- `opc-project-structure`: dónde va cada archivo de la feature.
- `optiplant-security`: las reglas MCP de seguridad.
