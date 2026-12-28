---
name: quality-gates-sonarqube
description: Estándares de codificación obligatorios derivados del perfil SonarQube "SonarQubeQAS" (753 reglas activas para JavaScript/TypeScript, C#/.NET y CSS). Úsala SIEMPRE que escribas, modifiques, revises o refactorices código en JS, TS, JSX/TSX, React, C#, .NET, ASP.NET, CSS, SCSS o Less, aunque el usuario no mencione SonarQube, calidad, quality gates ni linters. Úsala también para corregir hallazgos de un análisis de Sonar (claves tipo S3776, S1481, S6418), para revisar un pull request, para estimar si un cambio pasará el quality gate, o cuando el usuario pida "seguir los lineamientos", "el estándar del equipo" o "las buenas prácticas de la compañía".
---

# Quality Gates — perfil SonarQubeQAS

Este es el estándar de código de la organización. Está derivado directamente de los
perfiles de calidad exportados desde SonarQube, no de buenas prácticas genéricas:
si una regla está aquí, el análisis la va a reportar y el quality gate la va a exigir.

| Lenguaje | Perfil | Reglas activas | Catálogo |
|---|---|---|---|
| JavaScript / TypeScript / React | SonarQubeQAS (`js`) | 390 | `references/javascript.md` |
| C# / .NET | SonarQubeQAS (`cs`) | 323 | `references/csharp.md` |
| CSS / SCSS / Less | SonarQubeQAS (`css`) | 40 | `references/css.md` |

## Cómo trabajar con esto

**No leas los catálogos completos por defecto.** Son largos y la mayoría de reglas no
aplican a un cambio puntual. El flujo es:

1. **Antes de escribir** — aplica de memoria la sección *Reglas transversales* y los
   *Umbrales configurados* de este documento. Cubren la mayoría de hallazgos reales.
2. **Si el trabajo es sustancial** (módulo nuevo, refactor grande, revisión de PR completo)
   o si tocas un área especializada (seguridad, React, async, pruebas, accesibilidad),
   abre el catálogo del lenguaje y lee **solo la sección temática** correspondiente.
   Los catálogos están indexados por tema justo para eso.
3. **Si te dan un hallazgo con clave** (`S3776`, `S6418`, …) — búscala en el catálogo del
   lenguaje (busca la clave con Grep). Si el título no basta,
   consulta `https://rules.sonarsource.com/<lenguaje>/RSPEC-<numero>/`.
4. **Antes de entregar** — recorre la *Checklist de autorevisión* del final.

Los títulos de las reglas en los catálogos están en inglés a propósito: son literalmente
el texto que SonarQube muestra en sus reportes, así que se pueden cruzar palabra por
palabra contra la salida de un escaneo.

## Umbrales configurados

Estos números no son sugerencias: están parametrizados en el perfil. Respétalos exactamente,
porque un valor "razonable pero distinto" igual rompe el gate.

| Límite | JS/TS | C# | Regla |
|---|---|---|---|
| Complejidad cognitiva por función/método | ≤ 15 | ≤ 15 | `S3776` |
| Complejidad cognitiva por propiedad (getter/setter) | — | ≤ 3 | `S3776` |
| Parámetros por función/método | ≤ 7 | ≤ 7 | `S107` |
| Casos en un `switch` | ≤ 30 | ≤ 30 | `S1479` |
| Anidamiento de funciones/callbacks | ≤ 4 niveles | — | `S2004` |
| Complejidad de una expresión regular | ≤ 20 | — | `S5843` |
| Repeticiones de un mismo literal string | — | ≤ 3 | `S1192` |
| Profundidad de la jerarquía de herencia | — | ≤ 5 | `S110` |
| Parámetros genéricos (clase / método) | — | ≤ 2 / ≤ 3 | `S2436` |
| Tamaño máximo de archivo subido | 2 MB estándar, 8 MB en upload | 8 MiB | `S5693` |

Palabras que disparan detección de secretos embebidos (`S2068`, `S6418`) — nunca las uses
como valor literal ni como nombre de variable con valor real:
`password`, `pwd`, `passwd`, `passphrase`, `api_key` / `api-key` / `apikey`, `auth`,
`credential`, `secret`, `token`.

Convenciones de nombres parametrizadas:

- JS — clases: `^\$?[A-Z][a-zA-Z0-9]*$` (PascalCase, opcionalmente prefijado con `$`).
- C# — enums: `^([A-Z]{1,3}[a-z0-9]+)*([A-Z]{2})?$`; los enums `[Flags]` deben terminar en `s`.
- C# — campos de logger: `^_?[Ll]og(ger)?$` (`_logger`, `logger`, `_log`, `Log`).

## Reglas transversales

Aplican a los tres lenguajes y concentran la mayor parte de los hallazgos.

**Nada de secretos ni credenciales en el código.** Ni en literales, ni en comentarios, ni
en archivos de configuración versionados, ni "temporalmente para probar". Van en variables
de entorno o en un gestor de secretos. Esto es BLOCKER en JS y C# (`S6418`, `S6437`, `S2115`).

**Nada de código comentado** (`S125`, activa en C# y CSS). Si sirve, está en el control de
versiones; si no, sobra. Tampoco dejes imports, variables, campos privados, parámetros ni
asignaciones sin usar — hay reglas dedicadas para cada uno en los tres lenguajes
(`S1128`, `S1481`, `S1854`, `S1068`, `S1172`…).

**Cripto y TLS modernos.** MD5/SHA-1 y compañía están prohibidos para hashing (`S4790`);
en C#, las contraseñas necesitan un algoritmo lento con salt (`S5344`). TLS por debajo de
1.2 está prohibido (`S4423`) y nunca deshabilites la verificación del certificado (`S4830`)
—ni, en JS, la del hostname (`S5527`)—. Los JWT se firman y se verifican con algoritmos
fuertes (`S5659`); `none` no es una opción. Nada de criptografía propia (`S2257`, C#).

**Cero condicionales vacíos o mentirosos.** Funciones y bloques vacíos (`S1186`, `S108`),
condiciones siempre verdaderas o siempre falsas, ramas de `if`/`else` idénticas, `switch`
con un solo caso: todo eso se reporta. Un `catch` vacío es especialmente grave.

**Formato que no engaña.** Los condicionales empiezan en línea nueva (`S3972`); una sola
línea ejecutada condicionalmente debe estar indentada (`S3973`, C#). El código debe leerse
como se ejecuta.

**Los tests son código de producción.** Un archivo o clase de test sin ningún caso es
BLOCKER (`S2187`); un test sin aserciones también (`S2699`); una aserción incompleta
igual (`S2970`). No compares literales booleanos en aserciones (`S2701`).

**Complejidad.** Cuando `S3776` se dispara, la salida casi nunca es "poner un comentario":
extrae funciones con nombre, aplica cláusulas de guarda para reducir anidamiento, y saca
las condiciones compuestas a variables booleanas bien nombradas.

## JavaScript / TypeScript / React

El perfil tiene un peso fuerte en React (62 reglas), accesibilidad (32) y pruebas
(Jest, Vitest, Cypress, Playwright). Detalle completo en `references/javascript.md`.

**Lo esencial del lenguaje**

- `const` por defecto, `let` cuando reasignes, `var` nunca (`S3504`). Declara siempre
  explícitamente: una asignación a variable no declarada es BLOCKER (`S2703`).
- Usa `===` / `!==`; el `switch` necesita `break` incondicional en cada caso (`S128`, BLOCKER)
  y el `default` va al final (`S4524`).
- `Array.prototype.sort()` y `toSorted()` siempre con función comparadora (`S2871`).
  Los callbacks de métodos de array (`map`, `filter`, `reduce`…) siempre retornan (`S3796`).
- No pases argumentos de más a una función (`S930`), no uses `await` sobre algo que no es
  promesa (`S4123`), no metas operaciones asíncronas en un constructor (`S7059`).
- No exportes variables mutables (`S6861`). Los imports son relativos o por alias, nunca
  rutas absolutas del disco (`S6859`).
- Prefiere las APIs actuales: `trimStart()` / `trimEnd()` en vez de `trimLeft()` / `trimRight()`
  (`S7783`). El perfil incluye un bloque grande de reglas de modernización de sintaxis.

**React** — lee la sección *React, JSX y hooks* del catálogo antes de escribir componentes.
Lo que más se reporta:

- Hooks llamados correctamente, nunca condicionalmente ni dentro de bucles (`S6440`);
  `useState` no se invoca en el cuerpo de render (`S6442`) y su retorno se desestructura
  con nombres simétricos (`S6754`).
- Listas: siempre `key` (`S6477`), nunca el índice del array (`S6479`), y consistente entre
  renders (`S6486`).
- No definas un componente dentro de otro (`S6478`). Los componentes propios van en
  PascalCase (`S6770`).
- No mutes `this.state` directamente (`S6746`); usa el callback de `setState` cuando
  dependas del estado anterior (`S6756`). No llames al setter con su propia variable de
  estado (`S6443`).
- El value de un Context Provider necesita identidad estable (`S6481`), o rerenderiza todo
  el árbol.
- Nada de `this` en componentes funcionales (`S6757`), ni `findDOMNode` (`S6788`),
  ni `isMounted` (`S6789`), ni refs por string (`S6790`), ni métodos de ciclo de vida
  legacy (`S6791`), ni APIs deprecadas (`S6957`).
- No combines `children` con `dangerouslySetInnerHTML` (`S6761`) ni pases `children`
  como prop (`S6748`).

**Accesibilidad** — 32 reglas activas, incluidas de WCAG. Toda imagen lleva `alt`, todo
control de formulario lleva label asociado, no se usan handlers de click sobre elementos
no interactivos sin rol y manejo de teclado, y las celdas de tabla referencian sus
encabezados (`S5260`).

**Seguridad web** — no deshabilites la sanitización de Angular (`S6268`), ni las protecciones
CSRF (`S4502`). Verifica el origen en comunicaciones cross-origin (`S2819`). Nada de
ejecución dinámica de código con datos del usuario (`S1523`). Si el proyecto toca AWS,
hay 17 reglas de configuración de nube activas (S3, IAM, API Gateway): revísalas antes de
escribir infraestructura como código.

**Expresiones regulares** — deben ser sintácticamente válidas (`S5856`), no pueden causar
backtracking catastrófico (`S5852`) y no pueden superar complejidad 20 (`S5843`).

## C# / .NET

Detalle completo en `references/csharp.md`.

**Recursos y ciclo de vida**

- Todo `IDisposable` se libera, con `using` o `await using` (`S2930`, BLOCKER). Un método
  llamado `Dispose` tiene que implementar `IDisposable.Dispose` (`S2953`).
- Los finalizadores nunca lanzan excepciones (`S1048`). Nunca llames a `GC.Collect` (`S1215`).
- Nada de `Thread.Resume` / `Thread.Suspend` (`S3889`) ni de `SafeHandle.DangerousGetHandle` (`S3869`).

**Async / await**

- No bloquees sobre código asíncrono (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`);
  en Azure Functions es BLOCKER (`S6422`).
- Un método `Task`/`Task<T>` no `async` nunca retorna `null` (`S4586`); retorna `Task.FromResult`
  o `Task.CompletedTask`.
- Un `ValueTask` se consume una sola vez (`S5034`). `async` y `await` no se usan como
  identificadores (`S2306`).
- No hagas lock sobre `this`, sobre un `Type`, ni sobre strings u objetos con identidad
  débil (`S2551`, `S3998`); usa un objeto privado dedicado.

**Excepciones**

- No lances desde un `finally` (`S1163`) ni saltes fuera de él. No lances desde métodos
  donde nadie lo espera —constructores estáticos, `Dispose`, `Equals`, `GetHashCode`,
  `ToString`, operadores de igualdad (`S3877`).
- Los tipos de excepción son públicos (`S3871`). No captures `Exception` de forma genérica
  para tragártela.

**Herencia y diseño de API**

- Jerarquía de herencia ≤ 5 niveles (`S110`). Un constructor solo llama a métodos no
  sobrescribibles (`S1699`).
- No reduzcas la visibilidad de un miembro heredado (`S4015`) ni ocultes métodos de la
  clase base (`S4019`). Un override no cambia los valores por defecto de los parámetros
  (`S1006`) y conserva los nombres de la declaración base (`S927`).
- Nada de campos estáticos no constantes visibles (`S2223`). Los miembros de instancia no
  escriben en campos estáticos (`S2696`).
- Las propiedades no devuelven copias de colecciones o arrays (`S2365`); si es una copia,
  que sea un método.

**ASP.NET** — valida `ModelState.IsValid` en las acciones de controlador (`S6967`) y no
desactives la protección CSRF (`S4502`).

**Logging** — usa el campo logger con el nombre convenido (`^_?[Ll]og(ger)?$`, `S6669`),
plantillas de mensaje sintácticamente correctas (`S6674`) y no abuses de los niveles:
el perfil limita cuántas invocaciones de cada nivel se aceptan por bloque
(`S6664`: debug ≤ 4, información ≤ 2, warning ≤ 1, error ≤ 1).

**C# moderno** — hay reglas activas para no colisionar con las palabras clave contextuales
nuevas: `field`, `extension`, `partial`, `scoped` (`S8367`, `S8368`, `S8380`, `S8381`).

## CSS / SCSS / Less

Solo 40 reglas, pero 25 son bugs. Detalle en `references/css.md`.

- Colores, unidades y propiedades tienen que ser válidos (`S4647`, `S4653`, `S4654`, todos
  BLOCKER). Un typo en un nombre de propiedad no falla en tiempo de build pero sí en el gate.
- `calc()` necesita espacios alrededor de los operadores (`S4650`, BLOCKER):
  `calc(100% - 20px)`, nunca `calc(100%-20px)`.
- Las custom properties se consumen con `var()` (`S8765`, BLOCKER).
- Nada de comentarios `//` en CSS puro (`S4668`, BLOCKER); usa `/* */`. En SCSS/Less sí es válido.
- No pongas una shorthand después de la longhand que sobrescribe (`S4657`); el orden importa.
- Sin duplicados: selectores (`S4666`), propiedades dentro de un bloque (`S4656`), nombres
  de fuente (`S4648`), selectores de keyframe (`S8773`), imports (`S1128`).
- Sin sobras: bloques vacíos (`S4658`), archivos vacíos (`S4667`), punto y coma de más
  (`S1116`), comentarios multilínea vacíos (`S4663`), reglas anidadas redundantes (`S8769`),
  código comentado (`S125`).
- Los `@import` van antes que cualquier otra declaración (`S8778`). Nada de `!important`
  dentro de `@keyframes` (`S4655`), ni features CSS deprecadas (`S1874`), ni at-rules con
  prefijo de proveedor (`S8759`).
- Toda declaración `font-family` termina con una familia genérica (`S4649`).
- Los selectores deben ser conocidos (`S4670`). El perfil ya exceptúa custom elements y los
  prefijos `mat-`, `md-`, `fa-`; para Angular/Vue están permitidos `::ng-deep`, `::v-deep`,
  `:deep`, y las at-rules de SCSS/Tailwind (`@mixin`, `@apply`, `@layer`, `@theme`…).
- Accesibilidad (WCAG): contraste suficiente entre texto y fondo (`S7924`), no restrinjas
  la orientación de la página con `transform` (`S7923`), y no uses `!important` en
  propiedades de espaciado de texto dentro de atributos `style` (`S7925`).

## Cuando corriges hallazgos de un escaneo

Trabaja por severidad descendente: BLOCKER → CRITICAL → MAJOR → MINOR. Para cada hallazgo:

1. Identifica la clave y qué exige realmente la regla (catálogo del lenguaje).
2. Arregla la causa, no el síntoma. Reordenar código para que el analizador deje de verlo
   no cuenta; tampoco renombrar una variable para esquivar un detector de secretos.
3. Menciona la clave en el mensaje de commit o en el comentario del PR (`fix(S3776): …`),
   para que quede la trazabilidad.
4. Si de verdad hay un falso positivo, propón la supresión explícita con justificación escrita
   (`// NOSONAR` con motivo en JS, `#pragma warning disable` con comentario en C#) y avísale
   al usuario en vez de aplicarla en silencio. Suprimir sin justificar es peor que el hallazgo.

Si un requisito del usuario choca de frente con una regla del perfil, no la ignores en
silencio ni la apliques a la fuerza: señala el conflicto, explica qué regla se rompería y
propón la alternativa que cumple.

## Checklist de autorevisión

Recórrela antes de entregar cualquier código:

- [ ] Ningún secreto, credencial, token, cadena de conexión ni URL con auth embebida.
- [ ] Ninguna función supera 15 de complejidad cognitiva ni 7 parámetros.
- [ ] Sin código comentado, imports sin usar, variables sin usar ni campos privados sin leer.
- [ ] Sin bloques ni funciones vacías; sin `catch` que se traga la excepción.
- [ ] Todas las rutas de retorno cubiertas; sin condiciones invariantes ni ramas duplicadas.
- [ ] Recursos liberados (`using` / `IDisposable` en C#, cleanup de efectos y listeners en JS).
- [ ] Sin bloqueos sobre código async; sin `.Result` / `.Wait()` en C#.
- [ ] Cripto, TLS y hashing dentro de lo permitido; sin verificaciones deshabilitadas.
- [ ] Tests con aserciones reales y completas; ningún archivo de test vacío.
- [ ] Si hay UI: `alt`, labels, roles y navegación por teclado en su sitio.
- [ ] Si hay CSS: propiedades, unidades y colores válidos; `calc()` con espacios.
- [ ] Nombres según las convenciones parametrizadas del perfil.

## Archivos de esta skill

- `references/javascript.md` — 390 reglas agrupadas por tema, con severidad y parámetros.
- `references/csharp.md` — 323 reglas agrupadas por tema.
- `references/css.md` — 40 reglas agrupadas por tema.
