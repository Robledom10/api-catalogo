---
name: optiplant-sonar
description: "Use when writing or changing C# code or tests in Optiplant.Core or a backend, before every commit, or when SonarQube rejects a pull request (PR Files Gate: ERROR, Issues: N). Covers: why the PR Files Gate fails with any new issue of any severity, INFO included, even with the Quality Gate OK; the rules that already failed a PR, each with its wrong and right C# (S3776 cognitive complexity, S3358 nested ternary, S108 empty block, S3011 non-public reflection, S6667 logging in catch, CA1873 LoggerMessage, SYSLIB1045 GeneratedRegex, xUnit2032, CA1822 and S1118, CA1861); how to suppress (SuppressMessage with Justification or a #pragma next to the line, never NOSONAR); a pre-commit checklist; and how to see the same issues locally (the build SARIF plus SonarAnalyzer.CSharp from outside the repo). Trigger keywords: Sonar, SonarQube, SonarAnalyzer, quality gate, PR Files Gate, cognitive complexity, nested ternary, empty block, LoggerMessage, GeneratedRegex, SuppressMessage, NOSONAR, IsAssignableFrom."
---

# Optiplant.Core — Código que pasa Sonar a la primera

Cada PR a `01_DESARROLLO` pasa por SonarQube (`bitbucket-pipelines.yml`: `dotnet sonarscanner begin`, `dotnet build`,
`dotnet sonarscanner end`). Este skill dice qué mira Sonar, por qué rechaza un PR que compila sin advertencias nuevas,
cómo escribir el código para que no marque nada y cómo verlo en local antes del push. Las reglas y los ejemplos salen
del rechazo del PR #121 del core: 22 problemas en el servicio MCP y sus pruebas.

## 1. Cuándo usarlo / cuándo no

**Úsalo** al escribir o cambiar cualquier `.cs` del repo, de código o de pruebas, antes de cada commit y cuando Sonar
rechaza un PR.

**No lo uses** para decidir qué se loguea (`optiplant-logging`, `optiplant-security`) ni qué garantiza el MCP
(`optiplant-mcp-core`). Este skill dice cómo escribirlo para que Sonar no lo marque.

## 2. Qué revisa Sonar en un PR y por qué falla

- El reporte del PR trae dos compuertas. El **Quality Gate** general puede estar en OK y el PR se rechaza igual por el
  **PR Files Gate**: `PR Files Gate: ERROR | Issues: 22`.
- El PR Files Gate falla con **cualquier** problema nuevo en los archivos del PR, de cualquier severidad: BLOCKER,
  CRITICAL, MAJOR, MINOR e INFO. Un INFO en una prueba lo rechaza igual que un crítico.
- Cuenta lo que el PR cambia: sus líneas nuevas o modificadas (en un archivo nuevo, todas). Un problema viejo en una
  línea que no tocas no cuenta; si la tocas, pasa a contar.
- Sonar junta dos fuentes:
  - sus reglas `S*` (SonarAnalyzer, perfil *Sonar way*);
  - los diagnósticos de Roslyn que reporta el build (`CA*`, `SYSLIB*`, `ASP*`, `CS*`, `xUnit*`), **también los de
    severidad sugerencia**, que `dotnet build` no muestra. Por eso compilar sin advertencias nuevas no basta.
- En las pruebas, Sonar no aplica las reglas `S*` que son solo de código principal (como S3011 o S6667); los
  diagnósticos de Roslyn cuentan igual.

**La regla: cero problemas nuevos en lo que tocas.**

## 3. Reglas

| Regla | Qué detecta | Cómo se escribe bien |
|---|---|---|
| S3776 | Método con complejidad cognitiva mayor que 15 | Retornos tempranos y métodos privados con un nombre que diga qué deciden (§3.1) |
| S3358 | Un ternario dentro de otro | Un `if` con retorno y, a lo sumo, un ternario |
| S108 | Bloque vacío (`catch`, `if`, `else`…) | Quitarlo; si tiene que existir, un comentario dentro que diga por qué está vacío |
| S3011 | Reflexión con `BindingFlags.NonPublic` | Evitarla; si es parte de un control, supresión justificada (§4) y una prueba que diga por qué |
| S6667 | Log dentro de un `catch` que no pasa la excepción | Pasar `ex` como primer argumento, o no loguear ahí si otra pieza ya lo registra; nunca datos personales ni contenido |
| CA1873 | Argumentos de log que se evalúan aunque el nivel esté apagado (boxing, arreglo `params`, llamadas). Marca `LogTrace`, `LogDebug`, `LogInformation` y `LogCritical`; no `LogWarning` ni `LogError` | Toda línea de log nueva, con métodos `[LoggerMessage]` (§3.6) |
| SYSLIB1045 | `new Regex(patrón)` o `Regex.Match(texto, patrón)` con un patrón fijo | `[GeneratedRegex]` en una clase `partial` |
| xUnit2032 | `Assert.IsAssignableFrom<T>(x)` | `Assert.IsType<T>(x, exactMatch: false)` |
| CA1822 | Método que no usa datos de la instancia | `static`; si todos los miembros quedan estáticos, también la clase (si no, S1118) |
| CA1861 | Arreglo constante como argumento (`new[] { "a" }`) | Campo `private static readonly` |

Al corregir aparecieron otras cuatro, que también cuentan: **S1118** (clase con solo miembros estáticos y constructor
público: hacerla `static`), **CA1869** (`new JsonSerializerOptions()` en cada llamada: un campo `static readonly`),
**CA2263** (`CreateJsonTypeInfo(typeof(T), …)`: la sobrecarga genérica `CreateJsonTypeInfo<T>(…)`) y **S107** (más de 7
parámetros, también en un método `[LoggerMessage]`, §3.6).

### 3.1 S3776, complejidad cognitiva (máximo 15 por método)

Cómo se cuenta:

- **+1** por cada `if`, `else if`, `else`, ternario, `switch`, `for`, `foreach`, `while`, `do`, `catch` y `goto`.
- **+1 más por cada nivel de anidación** en `if`, ternario, `switch`, bucles y `catch`: un `if` dentro de un `foreach`
  dentro de otro `if` suma 3. Las lambdas y las funciones locales también anidan lo que llevan dentro. `else` y
  `else if` no suman anidación.
- **+1 por cada secuencia** de operadores lógicos iguales: `a && b && c` suma 1; `a && b || c` suma 2. Los
  combinadores de patrones cuentan igual: `or` como `||` y `and` como `&&` (`x is 1 or 2` suma 1;
  `x is > 1 and < 5 or 9` suma 2).
- **+1** por recursión. `?.` y `??` no suman.

Cómo bajarla sin cambiar lo que hace:

1. **Retorno temprano** para el caso que no aplica: saca un nivel de anidación a todo lo que sigue.
2. **El cuerpo de un bucle a un método** que devuelve lo que decidió (`DescribeValue(name, value)` devuelve el resumen y
   el recurso), y cada rama a uno con nombre (`DescribeNumber`, `DescribeText`, `IsIdentifier`).
3. **Una cadena de `if`/`else if` que asigna** pasa a un método que devuelve el valor con retornos, o `null` si no
   aplica (`CleaningGetter(type, get)`).
4. **Un `try`/`catch`** pasa a su propio método (`Write(services, logger, entry)`).
5. **Una condición larga** pasa a un método booleano con nombre (`IsStringSequence(type)`).

En un control de seguridad (auditoría, limpieza de contenido no confiable, catálogo) el código se mueve tal cual: antes
de moverlo, cada rama tiene una prueba que falla si se rompe (`optiplant-mcp-core`, §3).

```csharp
// ❌ 27: if dentro de if dentro de foreach dentro de if
if (arguments is JsonObject properties)
{
    foreach (var (name, value) in properties)
    {
        if (keepsValue && value is JsonValue number && number.GetValueKind() == JsonValueKind.Number)
        {
            if (raw.Length > MaxNumberLength) { /* ... */ }
            else
            {
                summary[name] = JsonNode.Parse(raw);
                if (isId) { resources.Add(JsonNode.Parse(raw)); }
            }
        }
        else if (value is JsonValue text && text.GetValueKind() == JsonValueKind.String) { /* if/else */ }
        else { /* ... */ }
    }
}

// ✅ retorno temprano y un método por decisión
if (arguments is not JsonObject properties)
{
    return (summary.ToJsonString(), resources.ToJsonString());
}

foreach (var (name, value) in properties)
{
    // ...
    var (described, resource) = DescribeValue(name, value);
    summary[name] = described;
    if (resource is not null)
    {
        resources.Add(resource);
    }
}
```

### 3.2 S3358, ternarios anidados

```csharp
// ❌
return string.IsNullOrEmpty(correlationId) ? Missing : Shape().IsMatch(correlationId) ? correlationId : Invalid;

// ✅
if (string.IsNullOrEmpty(correlationId))
{
    return Missing;
}

return Shape().IsMatch(correlationId) ? correlationId : Invalid;
```

### 3.3 S108, bloques vacíos

Un bloque con un comentario no cuenta como vacío. El comentario dice por qué está vacío; no se agrega código muerto.

```csharp
// ❌ el comentario está antes: el bloque queda vacío
// Does not catch: the filter logs any other failure of the sink (a bug of its own) and returns false.
catch (Exception ex) when (LogUnexpectedWriteFailure(logger, ex, entry))
{
}

// ✅ el comentario, dentro
catch (Exception ex) when (LogUnexpectedWriteFailure(logger, ex, entry))
{
    // Does not catch: the filter logs any other failure of the sink (a bug of its own) and returns false.
}
```

### 3.4 S3011, reflexión no pública

```csharp
// ❌ Sonar lo marca y nada dice si es seguro
private const BindingFlags ToolMethods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

// ✅ la reflexión no pública es el control: se suprime con su porqué, y una prueba lo fija
//    (CatalogTests.Catalogo_VeLasToolsNoPublicasYDeInstancia_ComoElSdk)
[SuppressMessage("Major Code Smell", "S3011:Reflection should not be used to increase accessibility of classes, methods, or fields", Justification = "The catalog must see the same methods the SDK discovers, non-public ones included: otherwise a non-public tool would skip the security checks.")]
private const BindingFlags ToolMethods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
```

### 3.5 S6667, log en un `catch`

Reglas de la casa:

- Si otra pieza ya registra el evento (la auditoría MCP, `ExceptionHandlingMiddleware`), no se loguea en el `catch`.
- Si se loguea ahí, la excepción va como primer argumento: `LogError(ex, …)`.
- Si el mensaje de la excepción no puede ir al log (el de un proveedor puede nombrar el servidor o el login; el de una
  regla de negocio, traer contenido), no se pasa `ex`: un método `Log…` propio registra campos seguros (tipo, código,
  `SqlState`) y un comentario dice por qué, como `McpAuditMessageFilters.LogWriteFailure`. Es una decisión de seguridad
  que se revisa en el PR, no una forma de esquivar la regla.
- Nunca datos personales, tokens ni contenido (`optiplant-logging`, L4).

```csharp
// ❌ log en el catch sin la excepción, y duplicado: la auditoría ya registra el rechazo
catch (BusinessRuleException ex)
{
    logger?.LogInformation("Tool MCP {Tool} rechazada por la regla de negocio {ErrorCode}", context.Params?.Name, ex.ErrorCode);
    return new CallToolResult { /* ... */ };
}

// ✅ la auditoría registra error_negocio con la tool y el código: aquí no se loguea
catch (BusinessRuleException ex)
{
    return new CallToolResult { /* ... */ };
}
```

### 3.6 CA1873, `[LoggerMessage]`

```csharp
// ❌ boxing de los int y un arreglo params en cada llamada, aunque Information esté apagado
logger.LogInformation(
    "Llamada a tool MCP Tool={Tool} UserId={UserId} ClientId={ClientId} Result={Result} DurationMs={DurationMs} CorrelationId={CorrelationId}",
    entry.Tool, entry.UserId, entry.ClientId, entry.Result, entry.DurationMs, entry.CorrelationId);

// ✅ generado al compilar: tipado, sin boxing, y no formatea si el nivel está apagado
internal sealed partial class LogMcpAuditSink(ILogger<LogMcpAuditSink> logger) : IMcpAuditSink
{
    public void Write(McpAuditEntry entry) =>
        LogToolCall(entry.Tool, entry.UserId, entry.ClientId, entry.Result, entry.ErrorCode, entry.DurationMs, entry.CorrelationId);

    // Instance method: the generator takes the logger of the primary constructor, so it is not one more parameter (S107).
    [LoggerMessage(Level = LogLevel.Information, Message = "Llamada a tool MCP Tool={Tool} UserId={UserId} ClientId={ClientId} Result={Result} ErrorCode={ErrorCode} DurationMs={DurationMs} CorrelationId={CorrelationId}")]
    private partial void LogToolCall(string tool, int userId, string clientId, string result, string? errorCode, int durationMs, string correlationId);
}
```

- Un método `partial` en una clase `partial`: `static`, con el `ILogger` como primer parámetro
  (`LogRegistryVerified(logger, uri, prefix, applicationId)`), o de instancia, si la clase tiene un `ILogger` en un campo
  o en el constructor primario. Si va una excepción, es un parámetro `Exception`.
- S107 (más de 7 parámetros) cuenta también el `ILogger` de un método `static`: con siete valores, el método va de
  instancia, como `LogToolCall`.
- Al reemplazar un log se conservan el nivel, la plantilla y los nombres de las propiedades: cada parámetro se llama
  como su marcador (`{UserId}` y `userId`), y una prueba fija las propiedades
  (`AuditTests.Auditoria_PorDefecto_VaAlLogSinArgumentos`). Un campo nuevo (aquí, `ErrorCode`, cuando el filtro de
  errores de negocio dejó de loguear) entra en la plantilla y en esa prueba, con otra que lo pide
  (`Auditoria_PorDefecto_ErrorNegocio_RegistraElCodigoSinElMensaje`).
- CA1873 marca `LogTrace`, `LogDebug`, `LogInformation` y `LogCritical`, no `LogWarning` ni `LogError`. Por eso no
  aparecen las `LogWarning` y `LogError` que quedan en `McpAuditMessageFilters`. La regla de la casa es `[LoggerMessage]`
  para toda línea de log nueva, de cualquier nivel; una existente en `Warning` o `Error` se convierte cuando se reescribe.
- Sin `EventId`, el generador pone uno fijo y el nombre del método como nombre del evento, que algunos sinks muestran:
  el método se nombra por lo que registra (`LogToolCall`, `LogRegistryVerified`). Dos métodos de una clase no comparten
  `EventId` (SYSLIB1006).

### 3.7 SYSLIB1045, `[GeneratedRegex]`

```csharp
// ❌ el patrón se interpreta en tiempo de ejecución
private static readonly Regex ScopePattern = new(@"^[a-z0-9]{2,30}:(leer|escribir|eliminar)\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

// ✅ el código del patrón se genera al compilar
internal sealed partial class McpOptionsValidator(IHostEnvironment environment) : IValidateOptions<McpOptions>
{
    [GeneratedRegex(@"^[a-z0-9]{2,30}:(leer|escribir|eliminar)\z", RegexOptions.CultureInvariant)]
    private static partial Regex ScopePattern();

    // ScopePattern().IsMatch(scope)
}
```

- El mismo patrón y las mismas opciones, salvo `RegexOptions.Compiled`, que el generador ignora.
- La clase pasa a `partial`, también una clase de pruebas (`public partial class PathBaseTests`). Volver `partial` una
  clase pública no cambia su API.
- Sonar deja de marcar S6444 (regex sin timeout, un *security hotspot*), pero la exposición a ReDoS es la misma:
  `[GeneratedRegex]` no pone timeout. Si la regex recibe texto no confiable, dale un timeout
  (`[GeneratedRegex(patrón, opciones, matchTimeoutMilliseconds: 100)]`) o usa un patrón que no retroceda: anclado, sin
  cuantificadores anidados y de longitud acotada, como los que validan texto del cliente en el MCP
  (`^[A-Za-z0-9._:-]{1,128}\z`). `RegexOptions.NonBacktracking` no sirve con `[GeneratedRegex]`: no se genera y da
  SYSLIB1044.

### 3.8 xUnit2032, CA1822 y CA1861 (pruebas)

```csharp
// ❌ xUnit2032
Assert.IsAssignableFrom<IMcpToolCatalog>(catalog).Find(name);
// ✅
Assert.IsType<IMcpToolCatalog>(catalog, exactMatch: false).Find(name);

// ❌ CA1822: el método no usa la instancia
internal sealed class ConScope
{
    [McpServerTool(Name = "borrar_prueba"), McpToolClass(McpToolClass.Destructive)]
    public string Borrar() => string.Empty;
}
// ✅ método estático y, como ya no queda nada de instancia, clase estática (si no, S1118)
internal static class ConScope
{
    [McpServerTool(Name = "borrar_prueba"), McpToolClass(McpToolClass.Destructive)]
    public static string Borrar() => string.Empty;
}

// ❌ CA1861: un arreglo nuevo en cada evaluación
public static TheoryData<string[]> ScopesDistintos => new() { new[] { "otro:leer" }, new[] { "Prueba:leer" } };
// ✅
private static readonly string[] OtroPrefijo = ["otro:leer"];
private static readonly string[] PrefijoConMayuscula = ["Prueba:leer"];

public static TheoryData<string[]> ScopesDistintos => new() { OtroPrefijo, PrefijoConMayuscula };
```

Si el arreglo de CA1822 deja sin prueba un caso que cubría (aquí, una tool de instancia), agrega otra prueba que lo
cubra sin violar la regla: una tool que sí usa la instancia (`ToolsNoPublicasYDeInstancia` en `CatalogTests`).

## 4. Supresiones

- Suprimir es la excepción, no la salida fácil. Lo decide quien revisa el PR, y el porqué queda escrito.
- Solo dos formas, las de Roslyn, que Sonar respeta (el SARIF las marca como suprimidas, con su justificación):
  1. `[SuppressMessage("<categoría>", "<id>:<título>", Justification = "<por qué, en una línea>")]` en el miembro más
     chico posible (§3.4).
  2. `#pragma warning disable <id>` pegado a la línea y `#pragma warning restore <id>` justo después, con la
     justificación en la misma línea o en la anterior:

     ```csharp
     #pragma warning disable MCPEXP002 // Experimental in SDK 2.2.0: still a way to serve tools outside the catalog.
     var alternateCallTool = handlers.CallToolWithAlternateHandler;
     #pragma warning restore MCPEXP002
     ```

- Nunca `// NOSONAR`: apaga todas las reglas de la línea sin decir cuál ni por qué. Tampoco `<NoWarn>` en el
  `.csproj` ni un `.editorconfig` que baje la severidad de una regla.
- Si lo suprimido es parte de un control de seguridad, una prueba fija por qué existe.

## 5. Lista de verificación antes del commit

- [ ] Ningún método nuevo o tocado pasa de 15 de complejidad cognitiva, sin ternarios anidados ni bloques vacíos sin
      comentario.
- [ ] Toda línea de log nueva, con `[LoggerMessage]` (CA1873 marca `Trace`, `Debug`, `Information` y `Critical`; no
      `Warning` ni `Error`). En un `catch`, la excepción como primer argumento, o ningún log si otra pieza ya lo
      registra. Nunca datos personales ni contenido.
- [ ] Las regex de patrón fijo, con `[GeneratedRegex]`.
- [ ] Métodos sin estado, `static` (y su clase, si queda toda estática); arreglos constantes y `JsonSerializerOptions`,
      en campos `static readonly`.
- [ ] En pruebas, `Assert.IsType<T>(x, exactMatch: false)`, nunca `IsAssignableFrom`.
- [ ] Ninguna supresión sin justificación y ningún `NOSONAR`.
- [ ] Si refactorizaste un control de seguridad, cada rama movida tiene su prueba y esa prueba falla al romper la rama.
- [ ] El análisis local (§6) no lista nada.

## 6. Cómo verlo en local

`dotnet build` no basta: muestra las advertencias, pero no las sugerencias (`CA1873`, `CA1822`, `CA1861`,
`SYSLIB1045`, `xUnit2032`) ni las reglas `S*`. `-p:AnalysisMode=All` tampoco: sube a advertencia las `CA` (y muchas que
Sonar no reporta), pero no las `SYSLIB` ni las de xUnit. Lo que sirve es lo mismo que lee Sonar, el SARIF del build
(`ErrorLog`), con SonarAnalyzer agregado desde fuera del repo.

**Una vez.** Tres archivos en `$HOME/.sonar-local/`, fuera del repo. SonarAnalyzer no se agrega al `.csproj` ni a un
`Directory.Build.props` del repo.

`sonar-local.targets` agrega SonarAnalyzer (versión exacta) y escribe un SARIF por proyecto en `out/`.
`RestoreIgnoreFailedSources` deja restaurar el paquete de nuget.org aunque un feed privado sin credencial en la sesión
falle (los paquetes que ya están en la caché se usan igual):

```xml
<Project>
  <!-- Local only, outside the repo: SonarAnalyzer.CSharp plus one SARIF per project, the file Sonar reads. -->
  <PropertyGroup>
    <SonarLocalOut Condition="'$(SonarLocalOut)' == ''">$(MSBuildThisFileDirectory)out</SonarLocalOut>
    <ErrorLog>$(SonarLocalOut)/$(MSBuildProjectName).sarif,version=2.1</ErrorLog>
    <RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources>
    <GeneratePackageOnBuild>false</GeneratePackageOnBuild>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="SonarAnalyzer.CSharp" Version="10.35.0.4138" PrivateAssets="all" IncludeAssets="runtime; build; native; contentfiles; analyzers" />
    <EditorConfigFiles Include="$(MSBuildThisFileDirectory)sonar-local.globalconfig" />
  </ItemGroup>
  <Target Name="SonarLocalOutDir" BeforeTargets="CoreCompile">
    <MakeDir Directories="$(SonarLocalOut)" />
  </Target>
</Project>
```

`sonar-local.globalconfig` enciende las reglas del *Sonar way* que el paquete deja apagadas porque llevan un parámetro
(S3776 entre ellas). El servidor las aplica con estos mismos valores por defecto, S3776 con 15:

```ini
is_global = true

# Sonar way rules that SonarAnalyzer.CSharp leaves off as a package (they take a parameter).
# The server applies them with these same defaults: S3776 at 15.
dotnet_diagnostic.S107.severity = warning
dotnet_diagnostic.S110.severity = warning
dotnet_diagnostic.S1192.severity = warning
dotnet_diagnostic.S1479.severity = warning
dotnet_diagnostic.S2342.severity = warning
dotnet_diagnostic.S2436.severity = warning
dotnet_diagnostic.S3776.severity = warning
dotnet_diagnostic.S6664.severity = warning
dotnet_diagnostic.S6669.severity = warning
```

`sonar-local-issues.ps1` lista, de los SARIF, lo que Sonar reportaría en las líneas de C# que tu rama cambia respecto
de `01_DESARROLLO` (con lo que aún no está en un commit), sin lo que el código suprime:

```powershell
# What Sonar would report in the C# lines this branch changes against 01_DESARROLLO (committed or not), without what the
# code suppresses. -All also lists the old issues of the changed files, unmarked; "+" marks a changed line.
param([string]$Target = 'origin/01_DESARROLLO', [string]$Sonar = "$HOME/.sonar-local", [switch]$All)
$sarif = @(Get-ChildItem "$Sonar/out/*.sarif" -ErrorAction SilentlyContinue)
if ($sarif.Count -eq 0) { throw "No hay SARIF en $Sonar/out: corre antes el dotnet build con sonar-local.targets." }
$root = git rev-parse --show-toplevel
$base = git merge-base HEAD $Target
if ($LASTEXITCODE -ne 0 -or -not $base) { throw "Sin merge-base con ${Target}: corre git fetch origin 01_DESARROLLO." }
$changed = @{}
$file = $null
git -c core.quotepath=off -c core.safecrlf=false diff --no-color --no-ext-diff --src-prefix=a/ --dst-prefix=b/ -U0 $base -- '*.cs' | ForEach-Object {
    if ($_ -match '^\+\+\+ b/(.+)$') {
        $file = [IO.Path]::GetFullPath((Join-Path $root $Matches[1]))
        $changed[$file] = [Collections.Generic.HashSet[int]]::new()
    }
    elseif ($_ -match '^@@ .* \+(\d+)(?:,(\d+))? @@' -and $file) {
        $count = if ($Matches[2]) { [int]$Matches[2] } else { 1 }
        for ($i = 0; $i -lt $count; $i++) { [void]$changed[$file].Add([int]$Matches[1] + $i) }
    }
}
$sarif |
    ForEach-Object { (Get-Content $_ -Raw -Encoding UTF8 | ConvertFrom-Json).runs.results } |
    Where-Object { $_.locations -and -not $_.suppressions } |
    ForEach-Object {
        $location = $_.locations[0].physicalLocation
        $path = [IO.Path]::GetFullPath(([Uri]$location.artifactLocation.uri).LocalPath)
        $line = [int]$location.region.startLine
        if ($changed.ContainsKey($path)) {
            $isChanged = $changed[$path].Contains($line)
            if ($isChanged -or $All) {
                '{0} {1}:{2} {3} {4}' -f ($(if ($isChanged) { '+' } else { ' ' })), $path.Substring($root.Length + 1), $line, $_.ruleId, $_.message.text
            }
        }
    } |
    Sort-Object -Unique
```

**Cada vez**, en PowerShell, desde la raíz del repo:

```powershell
git fetch origin 01_DESARROLLO                 # the base the PR is compared with
$sonar = "$HOME/.sonar-local"
Remove-Item "$sonar/out" -Recurse -Force -ErrorAction SilentlyContinue
# In the core, the test project also builds the core; in a backend, its .csproj or .sln.
dotnet build tests/Optiplant.Core.Tests/Optiplant.Core.Tests.csproj -c Release --no-incremental "-p:CustomBeforeMicrosoftCommonTargets=$sonar/sonar-local.targets"
& "$sonar/sonar-local-issues.ps1"          # empty: nothing to fix
& "$sonar/sonar-local-issues.ps1" -All     # also the old issues of the files you changed
```

- Cada línea es `+ archivo:línea regla mensaje`. Sin salida, no hay nada que corregir.
- El build muestra además, como advertencias, las reglas `S*` de todo el repo: lo que cuenta es lo que lista el script.
- Un archivo nuevo entra en la lista desde que le haces `git add` (sin `git add` no aparece en el `git diff`).
- S3776 se marca en la línea de la firma: si cambiaste el cuerpo de un método y `-All` lo muestra, tómalo como tuyo.
- Un S6444 (regex sin timeout) es un *security hotspot*: el servidor no lo contó entre los problemas del PR #121. Con
  `[GeneratedRegex]` Sonar deja de marcarlo, pero el riesgo de ReDoS no cambia (§3.7).
- El siguiente `dotnet build` normal restaura sin SonarAnalyzer: en el repo no queda nada. Si en la sesión no está la
  credencial de un feed privado, esa restauración deja la advertencia NU1900 (no pudo leer los datos de vulnerabilidad
  de ese feed) en cada build, hasta una restauración que sí llegue al feed (`dotnet restore --force` con la
  credencial). Es del entorno, no del código.
- Verificado en este repo con Windows PowerShell 5.1 y .NET 10: sobre la base del PR #121 el SARIF trae los 22
  problemas del reporte, en las mismas líneas y con las mismas complejidades que el servidor (S3776 en 16, 21 y 27);
  después de la corrección, nada en las líneas cambiadas.

## 7. Skills relacionados

- `optiplant-logging`: qué se loguea y en qué nivel. Aquí, cómo se escribe (CA1873, S6667).
- `optiplant-security`: lo que nunca va a un log (R4).
- `optiplant-mcp-core`: refactorizar un control de seguridad del MCP (pruebas por rama, mutación).
- `optiplant-exceptions`: qué se atrapa y qué no.
- `optiplant-nuget-api`: cambios de un tipo público.
