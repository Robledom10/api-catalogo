---
name: optiplant-mcp
description: "Use when: activando el servidor MCP del core en un backend de Optiplant (AddModelContextProtocolFeature y UseModelContextProtocol), escribiendo la sección Mcp de appsettings, dando de alta el MCP en oauth.recursos con alta-mcp.sql, conectando Claude web o Claude Code, verificando con prueba-mcp.mjs, o depurando por qué el backend no arranca con MCP (MCP_REGISTRO_NO_COINCIDE, OptionsValidationException de Mcp:*), por qué /mcp responde 401 o 403, o por qué tools/list sale vacía. Covers: las dos líneas de Program.cs y el orden de UseAuthorization, la sección Mcp y sus variables de entorno, el registro de la Suite, la regla de acceso y el destino de auditoría intercambiables, el proxy con UseForwardedHeaders, por qué MCP Apps no se soporta en la fase 2, y las reglas R1 a R4, R8 y R9. Trigger keywords: MCP, Model Context Protocol, AddModelContextProtocolFeature, UseModelContextProtocol, McpFeatureBuilder, UseAccessRule, UseAuditSink, sección Mcp, Mcp:Enabled, Mcp:Resource, CanonicalUrl, Issuer, Mcp:Suite, AllowedOrigins, oauth.recursos, alta-mcp.sql, baja-mcp.sql, MCP_REGISTRO_NO_COINCIDE, McpBearer, resource_metadata, prueba-mcp.mjs, obtener-token-mcp.mjs, tools/list vacía, 401 en /mcp, 403 en /mcp, MCP Apps, EnableApps, MCPEXP003, MapInboundClaims."
---

# Optiplant.Core — Activar el MCP en un backend

El MCP es un servicio del core (`Optiplant.Core.Services.MCPService`), opcional por backend, como Redis o WebSocket.
El servicio trae toda la seguridad fija: el backend activa el servicio, declara su sección `Mcp`, se da de alta en el
registro de la Suite y escribe sus tools (skill `optiplant-mcp-tools`). Nada de este skill apaga la seguridad.

**Solo tools:** en la fase 2 el servidor MCP sirve solo tools; los recursos y los prompts MCP no están soportados (con
alguno registrado el backend no arranca), y MCP Apps tampoco (R8).

Referencia completa: `Services/MCPService/README.md` del core (con «Cambios incompatibles»).

## 1. Cuándo usarlo / cuándo no

**Úsalo** para activar el MCP en un backend, configurarlo por ambiente, darlo de alta, conectar Claude, verificarlo, o
depurar un arranque fallido, un 401 o un 403 en `/mcp`.

**No lo uses** para:
- escribir o cambiar una tool → `optiplant-mcp-tools`;
- documentar el MCP del backend → `docs-mcp`;
- cambiar el servicio del core (`Services/MCPService`) → `optiplant-mcp-core`, solo en el repo del core;
- la autenticación REST (`UserAuthFilter`, `[SkipUserAuth]`) → `optiplant-auth`: es otro pipeline;
- el servidor de autorización → `suiteauth-oauth`, en el repo de SuiteAuth.

Este skill, `optiplant-mcp-tools` y `docs-mcp` llegan del core con cada versión (`update-backends.ps1`). **No los
adaptes ni los pongas en `.claude/skills/.sync-ignore`**: siguen al servicio. Lo propio del backend va en un skill suyo,
aparte, que los complementa.

## 2. Verdades (con su porqué)

| # | Verdad | Por qué |
|---|---|---|
| V1 | El MCP vive dentro del backend y sus tools llaman a los mismos servicios del REST. El token de Claude nunca se reenvía | Una sola lógica de negocio; el token solo sirve para su audiencia |
| V2 | La identidad sale solo del token validado (`ICallerIdentity`). Ninguna tool recibe `userId` ni `idUsuario` | Un modelo no puede escoger a nombre de quién actúa |
| V3 | Token estricto de SuiteAuth: `iss` y `aud` exactos, `typ` `at+jwt`, RS256 o ES256, 30 s de margen. Sin token → 401 con `resource_metadata`, **también en Development** | Claude se conecta solo con la URL, y nadie entra con tokens ajenos |
| V4 | Falla cerrado: si no se puede validar a la persona, 403 | Una caída de la base no abre la puerta |
| V8 | Solo HTTP, sin stdio | stdio no lleva la identidad de una persona |
| V10 | El arranque falla ante una configuración inválida, una tool mal declarada o un registro que no coincide | El error aparece al desplegar, no cuando Claude falla |

## 3. Paso a paso

### 3.1 `Program.cs`: las dos líneas

```csharp
using Optiplant.Core.Services.MCPService.Extensions;

builder.AddOptiplantCoreWithUrls();
builder.Services.AddCustomServices();
builder.Services.AddModelContextProtocolFeature(builder.Configuration);   // 1

var app = builder.Build();

app.UseOptiplantCore();
app.UseModelContextProtocol();                                           // 2
app.UseHttpsRedirection();
app.UseAuthorization();   // explícito y DESPUÉS de UseOptiplantCore (R10)
app.MapControllers();
app.Run();
```

Detrás de un proxy que termina TLS (ingress, Cloudflare), agrega antes de `UseOptiplantCore()`:

```csharp
app.UseForwardedHeaders();   // con ForwardedHeadersOptions configurado para el proxy
app.UseAuthentication();     // explícito: la URL resource_metadata del 401 sale con el https del cliente
app.UseOptiplantCore();
```

Opciones (las dos **reemplazan** el valor por defecto):

```csharp
builder.Services.AddModelContextProtocolFeature(builder.Configuration, mcp => mcp
    .UseAccessRule<MiRegla>()        // por defecto SuiteAccessRule; extenderla hereda y llama base.Evaluate
    .UseAuditSink<MiDestino>());     // por defecto el log estructurado (LogMcpAuditSink)
```

- **Regla propia:** lo normal es heredar de `SuiteAccessRule` y llamar `base.Evaluate` (ejemplo en el README del
  servicio, §4). Una regla que no hereda reemplaza la de la Suite: exige un ADR en el backend (`docs-decisions`).
- **Destino propio:** la línea de log de éxito sale solo del destino por defecto. Un destino propio reporta sus fallas
  de E/S como `DbException` o `InvalidOperationException`: así el core las registra y la respuesta no cambia.

### 3.2 Sección `Mcp`

`appsettings.json` (en el mismo commit que la línea 1, skill `opc-appsettings`):

```json
"Mcp": {
  "Enabled": false,
  "Suite": "OPTIPLAN_WORKSPACE",
  "Server": { "Name": "inventario", "Version": "1.0.0" },
  "Resource": {
    "CanonicalUrl": "SET_VIA_ENV",
    "Issuer": "SET_VIA_ENV",
    "Scopes": [ "inv:leer" ]
  },
  "AllowedOrigins": []
},
"Logging": { "LogLevel": { "ModelContextProtocol": "Information" } }
```

Por ambiente, con variables de entorno:

| Variable | Valor |
|---|---|
| `Mcp__Enabled` | `true` donde el MCP se publica |
| `Mcp__Resource__CanonicalUrl` | `https://<host público del API>/mcp`, sin barra final. Es el `aud` exacto de los tokens |
| `Mcp__Resource__Issuer` | El emisor de SuiteAuth tal como lo publica, con su barra final (`https://<suiteauth>/`) |

- `Mcp:Suite` es la base de la Suite y debe ser `DB_NAME()` de la conexión `Database:Default` (el SQL Server de la Suite,
  el mismo de `TokenService`).
- `Mcp:Resource:Scopes`: `<prefijo>:<nivel>`, con un prefijo único y solo los niveles que ya tienen tools (`leer`,
  `escribir`, `eliminar`).
- `Mcp:AllowedOrigins` solo hace falta para un cliente de navegador (por ejemplo el MCP Inspector,
  `http://localhost:6274`). Claude no manda `Origin`.
- No agregues rutas MCP a `Origin:ExcludedPaths`: el core las excluye solo.

### 3.3 Alta en el registro de la Suite

Con `Mcp:Enabled = true` el backend no arranca sin su registro en `oauth.recursos`. El alta la corre una persona, por PR,
con `docs/db/scripts/alta-mcp.sql` del repo de SuiteAuth (`global-suite-home-backend`), en la base de la Suite:

| Parámetro | Valor |
|---|---|
| `@uri` | Igual a `Mcp:Resource:CanonicalUrl` (exacta, también en mayúsculas) |
| `@prefijo` | El prefijo de los scopes (`inv`) |
| `@nombre` | El nombre que ve la persona al consentir |
| `@id_aplicacion` | El módulo de `dbo.aplicacion` que la persona debe tener, o `NULL` |
| `@usuario_backend` | El usuario de base del backend: recibe `SELECT` sobre el registro |
| `@niveles` | Los niveles: `prefijo + ':' + nivel` debe dar exactamente `Mcp:Resource:Scopes` |

El script se puede repetir. SuiteAuth lo reconoce en 1 minuto, sin desplegar. El backend lee el registro **una vez, al
arrancar**: un cambio (por ejemplo, del módulo) exige reiniciarlo. La baja es `baja-mcp.sql`.

### 3.4 Arrancar

El log de arranque debe mostrar:

```text
Registro MCP verificado: https://<host>/mcp, prefijo inv, módulo <id o vacío>
Regla de acceso MCP: Optiplant.Core.Services.MCPService.Services.SuiteAccessRule
```

### 3.5 Conectar Claude

- **Claude web:** conector personalizado con la URL canónica.
- **Claude Code:** `claude mcp add --transport http <nombre> https://<host>/mcp` y después `/mcp` para autenticarse.

Claude descubre SuiteAuth por la metadata, abre el login con Google y la pantalla de consentimiento. No hay `client_id`
ni secreto que repartir.

### 3.6 Verificar y documentar

Ver §6. Después, `docs/mcp/README.md` del backend (skill `docs-mcp`).

## 4. Reglas

- **R1 — `[Authorize]` estándar, nunca un atributo propio.** El core protege todo `/mcp` con su política
  (`McpPolicies.Endpoint`). Cada tool exige su scope con el `[Authorize(Policy = McpPolicies.ScopePrefix + "<scope>")]`
  de ASP.NET, que aplican los filtros de autorización del SDK. `[SkipUserAuth]` no aplica al MCP, y `[AllowAnonymous]`
  en una tool impide el arranque.
- **R2 — Ningún esquema del MCP se llama `"Bearer"`.** `AddOptiplantCore` registra `"Bearer"` para el JWT de la Suite.
  El MCP usa `McpBearer` (`McpAuthenticationSchemes.Bearer`). El backend no registra esquemas propios para el MCP.
- **R3 — Nunca `services.AddAuthentication("<esquema>")` con nombre.** Ese overload fija el `DefaultScheme` de toda la
  app. Hoy el REST se salva porque el core fija `DefaultAuthenticateScheme` y `DefaultChallengeScheme` en `Bearer`, pero
  lo que cae al `DefaultScheme` cambia y la app queda dependiendo de ese detalle. El core usa `AddAuthentication()` sin
  argumento.
- **R4 — Las tools van en el ensamblado de entrada, o se pasa `toolsAssembly`.** El valor por defecto es
  `Assembly.GetEntryAssembly()`. Si las tools viven en otro proyecto:
  `AddModelContextProtocolFeature(builder.Configuration, toolsAssembly: typeof(ProductosMcpTools).Assembly)`.
- **R8 — Ni recursos, ni prompts, ni MCP Apps en la fase 2.** El servidor solo sirve tools: un recurso o un prompt del
  SDK (`WithResources`, `WithPrompts`, `ResourceCollection`, `PromptCollection`), también si llegan por handlers propios del SDK (`With…Handler`), impide el arranque, y
  `Mcp:Server:EnableApps = true` también, porque MCP Apps sirve recursos `ui://` (y el SDK lo marca experimental,
  `MCPEXP003`). `EnableApps` queda en `false` y ninguna tool usa `[McpAppUi]`. Si una fase posterior los habilita, será
  con las piezas del SDK, nunca con un atributo propio.
- **R9 — Los claims llegan con su nombre corto.** El core fija `MapInboundClaims = false`: llegan `sub`, `client_id`,
  `scope` (un claim separado por espacios) y `name`, nunca las URIs largas (`ClaimTypes.NameIdentifier` es `null`). Para
  la persona usa `ICallerIdentity`; si de verdad necesitas un claim, `McpClaims`.
- **R10 — `UseAuthorization()` explícito y después de `UseOptiplantCore()`.** Si no está, ASP.NET lo agrega al inicio del
  pipeline, antes del `UsePathBase`, y con `PATH_BASE` todo endpoint con `[Authorize]` (también `/mcp`) falla.
- **R11 — Sin interruptores.** No hay opción para abrir `/mcp` en Development, relajar el token, saltar el registro ni
  apagar la auditoría. Si algo «estorba» al desarrollar, se usan tokens de QA (`obtener-token-mcp.mjs`).
- **R12 — Logs con `ModelContextProtocol` en `Information` o más.** En `Trace` el SDK registra los mensajes completos,
  con contenido.

Las reglas R5 a R7 del skill anterior ya no aplican: ver «Cambios incompatibles» en el README del servicio.

## 5. Anti-patrones (con el error real)

| Lo que se hace | Lo que pasa | Arreglo |
|---|---|---|
| `Mcp__Enabled=true` sin el alta | No arranca: `McpConfigurationException` (`MCP_REGISTRO_NO_COINCIDE`) `No hay registro de MCP para 'https://…/mcp' en oauth.recursos de 'OPTIPLAN_WORKSPACE': se da de alta con el script de alta antes de arrancar.` | Correr `alta-mcp.sql` (§3.3) |
| `Mcp:Suite` distinta de la base de `Default` | No arranca: `Mcp:Suite es 'X', pero la conexión Default apunta a la base 'Y': el registro de MCP se lee de la base de la Suite.` | Poner en `Mcp:Suite` el `DB_NAME()` de `Default` |
| Niveles del alta distintos de `Resource:Scopes` | No arranca: `Los scopes del registro de MCP (inv:leer) no son los de Mcp:Resource:Scopes (inv:escribir, inv:leer).` | Igualar el alta y la configuración |
| Registro dado de baja | No arranca: `El registro de MCP de '…' está inactivo (oauth.recursos.activo = 0).` | Reactivarlo con el alta, o apagar `Mcp:Enabled` |
| `CanonicalUrl` con barra final, `http` o `SET_VIA_ENV` | No arranca: `OptionsValidationException` `Mcp:Resource:CanonicalUrl debe ser una URL https absoluta sin barra final (https://<host público>/mcp).` | Variable de entorno con la URL exacta |
| `Issuer` en `localhost` fuera de Development | No arranca: `Mcp:Resource:Issuer apunta a un emisor local (localhost): solo se admite en Development.` | El emisor público de SuiteAuth |
| SQL Server caído al arrancar | No arranca (V10, falla cerrado) | Arreglar la base y reiniciar |
| `AddAuthentication().AddJwtBearer("Bearer", …)` en el backend | No arranca: `InvalidOperationException: Scheme already exists: Bearer` (R2) | No registrar esquemas para el MCP |
| `AddAuthentication("McpBearer")` | Fija el `DefaultScheme` de toda la app (R3); el REST sigue en `Bearer` solo porque el core fija sus valores por defecto de autenticación y challenge | `AddAuthentication()` sin argumento, o nada |
| Tools en otro proyecto sin `toolsAssembly` | Arranca con un `Warning` `Mcp:Enabled = true y el servidor MCP no tiene tools: revise toolsAssembly (R4) de AddModelContextProtocolFeature, que por defecto es el ensamblado de entrada.`, y `tools/list` responde una lista vacía (R4) | Pasar `toolsAssembly` |
| `Mcp__Server__EnableApps=true` | No arranca: `OptionsValidationException` `Mcp:Server:EnableApps debe ser false: MCP Apps no está soportado en la fase 2.` (R8) | `EnableApps` en `false` o sin la clave |
| `services.AddMcpServer().WithResources(…)` o `.WithPrompts(…)` | No arranca: `McpConfigurationException` (`MCP_CONFIGURACION_INVALIDA`) `El servidor MCP tiene recursos: 'ui://…': la fase 2 solo sirve tools; los recursos, los prompts y la completion MCP no están soportados.` (R8) | Quitarlos; lo que entregaban va como una tool |
| Sin `UseAuthorization()` explícito, con `PATH_BASE` | `/mcp` y todo `[Authorize]` del REST fallan con `InvalidOperationException: Endpoint … contains authorization metadata, but a middleware was not found that supports authorization.` (R10) | `app.UseAuthorization()` después de `UseOptiplantCore()` |
| Detrás del proxy sin `UseForwardedHeaders()` antes de la autenticación | El 401 anuncia `resource_metadata="http://…"` y Claude no completa el descubrimiento | §3.1, bloque del proxy |
| `POST /mcp` sin token en Development «para probar» | 401 con `resource_metadata`: es lo correcto (V3) | Tokens de QA con `obtener-token-mcp.mjs` |
| MCP Inspector en el navegador sin `AllowedOrigins` | 403 en `/mcp` y en la metadata | Agregar su origen exacto a `Mcp:AllowedOrigins` |
| Cambiar `id_aplicacion` en el registro sin reiniciar | Sigue la regla del módulo viejo | Reiniciar el backend |
| `User.FindFirst(ClaimTypes.NameIdentifier)` en una tool | `null`: el claim llega como `sub` (R9) | `ICallerIdentity.UserId` |
| Regla propia sin heredar y sin ADR | El arranque registra `Regla de acceso MCP: … (reemplaza la de la Suite)`; la revisión lo rechaza | Heredar de `SuiteAccessRule` o escribir el ADR |
| `ModelContextProtocol` en `Trace` en QA o producción | Los mensajes completos, con contenido de documentos, quedan en el log (R12) | `Information` o más |

## 6. Cómo verificar

```bash
# 1. Sin token → 401 con resource_metadata (también en Development)
curl -si -X POST https://<host>/mcp -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"curl","version":"1"}}}' \
  | grep -i "^HTTP\|www-authenticate"
#    → HTTP/1.1 401 y WWW-Authenticate: Bearer resource_metadata="https://<host>/.well-known/oauth-protected-resource/mcp"

# 2. Metadata (RFC 9728): resource = URL canónica, authorization_servers = [Issuer], scopes_supported, resource_name.
#    Se pide la URL exacta que anunció el 401 (con PATH_BASE incluye la base: https://<host><PATH_BASE>/.well-known/…/mcp)
curl -s https://<host>/.well-known/oauth-protected-resource/mcp

# 3. Origin ajeno → 403
curl -si -X POST https://<host>/mcp -H "Origin: https://ajeno.ejemplo" -d '{}' | head -1

# 4. Tokens reales de QA (repo de SuiteAuth; nunca imprime el token)
node tools/dev/obtener-token-mcp.mjs --auth https://<suiteauth>/ --resource https://<host>/mcp --scope "inv:leer" \
  --salida tools/dev/.mcp-tokens.local.json

# 5. Chequeos de punta a punta (repo del backend)
MCP_TOKENS_FILE=<ruta>/.mcp-tokens.local.json node tools/dev/prueba-mcp.mjs https://<host>
#    → termina en "N/N OK" y sale con 0; 1 si un chequeo falla; 2 si falta el archivo de tokens
```

La plantilla `opc --mcp` trae `prueba-mcp.mjs` en versión genérica (los scopes esperados salen de `MCP_SCOPES`);
docs-platform tiene la completa, con sus 17 chequeos. El registro se revisa en la base de la Suite:

```sql
SELECT DB_NAME();
SELECT r.uri, r.prefijo, r.nombre, r.id_aplicacion, r.activo, s.nivel
FROM oauth.recursos r LEFT JOIN oauth.recurso_scopes s ON s.id_recurso = r.id
WHERE r.uri = N'https://<host>/mcp';
```

## 7. Skills relacionados

- `optiplant-mcp-tools`: escribir una tool, sus errores y su contenido no confiable.
- `docs-mcp`: `docs/mcp/README.md` y `docs/mcp/<Feature>.md` del backend.
- `opc-appsettings`: la sección `Mcp` dentro del contrato de configuración.
- `optiplant-security`: las reglas MCP de seguridad.
- `optiplant-auth`: el pipeline REST, que no se mezcla con el MCP.
- `docs-decisions`: el ADR de una regla de acceso propia.
