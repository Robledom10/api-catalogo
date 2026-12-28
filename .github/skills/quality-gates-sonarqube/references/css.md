# Catálogo de reglas — CSS / SCSS / Less

Perfil **SonarQubeQAS** · lenguaje `css` · **40 reglas activas**.

Cada regla se documenta en profundidad en `https://rules.sonarsource.com/css/RSPEC-<numero>/` (por ejemplo S3776 → `https://rules.sonarsource.com/css/RSPEC-3776/`). Consulta esa URL solo cuando el título no baste para entender qué exige la regla.

| Severidad | Reglas |
|---|---|
| BLOCKER | 7 |
| CRITICAL | 4 |
| MAJOR | 23 |
| MINOR | 6 |

## Índice

- [Bugs y fiabilidad](#bugs-y-fiabilidad) — 25 reglas
- [Accesibilidad (WCAG)](#accesibilidad-wcag) — 3 reglas
- [Mantenibilidad y limpieza](#mantenibilidad-y-limpieza) — 12 reglas

## Bugs y fiabilidad

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S4647` | BLOC | Bug | Color definitions should be valid |  |
| `S4650` | BLOC | Bug | "calc" operands should be correctly spaced |  |
| `S4653` | BLOC | Bug | Units should be valid | `ignoreFunctions` = `image-set, spacer, spacing, size, rem, em, fluid` |
| `S4654` | BLOC | Bug | CSS properties should be valid | `ignoreSelectors` = `/^:export.*/, /^:import.*/`<br>`ignoreTypes` = `composes, /^mso-/` |
| `S4668` | BLOC | Bug | Single line comment syntax should not be used |  |
| `S8765` | BLOC | Bug | Custom properties should be wrapped in "var()" when used as values |  |
| `S8775` | BLOC | Bug | At-rule descriptor values should be valid |  |
| `S4651` | CRIT | Bug | "linear-gradient" directions should be valid |  |
| `S4657` | CRIT | Bug | Shorthand properties that override related longhand properties should be avoided |  |
| `S4670` | CRIT | Bug | Selectors should be known | `ignore` = `custom-elements`<br>`ignoreTypes` = `/^(mat|md|fa)-/` |
| `S8774` | CRIT | Bug | An+B selectors should be matchable |  |
| `S4649` | MAJO | Bug | Font declarations should contain at least one generic font family |  |
| `S4655` | MAJO | Bug | "!important" should not be used on "keyframes" |  |
| `S4656` | MAJO | Bug | Properties should not be duplicated | `ignoreFallbacks` = `true` |
| `S4659` | MAJO | Bug | Pseudo-class selectors should be valid | `ignorePseudoClasses` = `local,global,export,import,deep` |
| `S4660` | MAJO | Bug | Pseudo-element selectors should be valid | `ignorePseudoElements` = `ng-deep,v-deep,deep` |
| `S4661` | MAJO | Bug | Media features should be valid |  |
| `S4662` | MAJO | Bug | "at-rules" should be valid | `ignoreAtRules` = `value,at-root,content,debug,each,else,error,for,function,if,include,mixin,return,warn,while,extend,use,forward,tailwind,apply,layer,container,theme,utility,custom-variant,source,plugin,config,reference,variant,/^@.*/` |
| `S8757` | MAJO | Bug | CSS annotations should be known |  |
| `S8767` | MAJO | Bug | CSS declarations should be placed in valid positions |  |
| `S8770` | MAJO | Bug | Descriptors within "at-rules" should be valid |  |
| `S8773` | MAJO | Bug | Keyframe selectors should not be duplicated |  |
| `S8776` | MAJO | Bug | Nesting selectors should have a scoping root |  |
| `S8777` | MAJO | Bug | "at-rule" preludes should be valid |  |
| `S8778` | MAJO | Bug | "@import" rules should precede all other statements |  |

## Accesibilidad (WCAG)

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S7924` | MAJO | Smell | Text and background colors should have sufficient contrast |  |
| `S7923` | MINO | Smell | CSS should not restrict page orientation using transform properties |  |
| `S7925` | MINO | Smell | Text spacing properties should not use "!important" in style attributes |  |

## Mantenibilidad y limpieza

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S125` | MAJO | Smell | Sections of code should not be commented out |  |
| `S4648` | MAJO | Smell | Duplicated font names should be removed |  |
| `S4652` | MAJO | Smell | Strings should not contain new lines |  |
| `S4658` | MAJO | Smell | Empty blocks should be removed |  |
| `S4666` | MAJO | Smell | Selectors should not be duplicated |  |
| `S4667` | MAJO | Smell | CSS files should not be empty |  |
| `S8759` | MAJO | Smell | "at-rules" should not be vendor-prefixed |  |
| `S8769` | MAJO | Smell | Redundant nested style rules should be removed |  |
| `S1116` | MINO | Smell | Extra semicolons should be removed |  |
| `S1128` | MINO | Smell | Duplicate imports should be removed |  |
| `S1874` | MINO | Smell | Deprecated CSS features should not be used |  |
| `S4663` | MINO | Smell | Multi-line comments should not be empty |  |
