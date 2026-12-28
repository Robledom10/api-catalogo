# Catálogo de reglas — JavaScript / TypeScript

Perfil **SonarQubeQAS** · lenguaje `js` · **390 reglas activas**.

Cada regla se documenta en profundidad en `https://rules.sonarsource.com/javascript/RSPEC-<numero>/` (por ejemplo S3776 → `https://rules.sonarsource.com/javascript/RSPEC-3776/`). Consulta esa URL solo cuando el título no baste para entender qué exige la regla.

| Severidad | Reglas |
|---|---|
| BLOCKER | 21 |
| CRITICAL | 48 |
| MAJOR | 201 |
| MINOR | 120 |

## Índice

- [Seguridad y datos sensibles](#seguridad-y-datos-sensibles) — 59 reglas
- [React, JSX y hooks](#react-jsx-y-hooks) — 62 reglas
- [Accesibilidad (WCAG / a11y)](#accesibilidad-wcag--a11y) — 2 reglas
- [Pruebas automatizadas](#pruebas-automatizadas) — 24 reglas
- [Expresiones regulares](#expresiones-regulares) — 18 reglas
- [Bugs y fiabilidad](#bugs-y-fiabilidad) — 59 reglas
- [Complejidad, tamaño y diseño](#complejidad-tamaño-y-diseño) — 8 reglas
- [Rendimiento](#rendimiento) — 18 reglas
- [Código muerto y redundante](#código-muerto-y-redundante) — 14 reglas
- [Legibilidad, convenciones y estilo](#legibilidad-convenciones-y-estilo) — 126 reglas

## Seguridad y datos sensibles

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2755` | BLOC | Vuln | XML parsers should not be vulnerable to XXE attacks |  |
| `S6265` | BLOC | Vuln | S3 buckets should not grant access to all users or authenticated users |  |
| `S6268` | BLOC | Vuln | Angular built-in sanitization should not be disabled |  |
| `S6270` | BLOC | Vuln | AWS resource-based policies should not grant public access |  |
| `S6302` | BLOC | Vuln | Policies should not grant all privileges |  |
| `S6329` | BLOC | Vuln | Public network access to cloud resources should be disabled |  |
| `S6333` | BLOC | Vuln | AWS API Gateway should require authentication |  |
| `S6418` | BLOC | Vuln | Secrets should not be hard-coded | `secretWords` = `api[_.-]?key,auth,credential,secret,token`<br>`randomnessSensibility` = `5.0` |
| `S6437` | BLOC | Vuln | Credentials should not be hard-coded |  |
| `S7639` | BLOC | Vuln | Wallet phrases should not be hard-coded |  |
| `S1523` | CRIT | Vuln | Dynamic code execution should not use user-controlled data |  |
| `S2598` | CRIT | Vuln | File uploads should be restricted |  |
| `S2819` | CRIT | Vuln | Origins should be verified during cross-origin communications |  |
| `S4423` | CRIT | Vuln | Weak SSL/TLS protocols should not be used |  |
| `S4426` | CRIT | Vuln | Cryptographic keys should be robust |  |
| `S4502` | CRIT | Vuln | CSRF protections should not be disabled |  |
| `S4790` | CRIT | Vuln | Weak hashing algorithms should not be used |  |
| `S4830` | CRIT | Vuln | Server certificates should be verified during SSL/TLS connections |  |
| `S5443` | CRIT | Vuln | Temporary files should not be created in publicly writable directories |  |
| `S5527` | CRIT | Vuln | Server hostnames should be verified during SSL/TLS connections |  |
| `S5542` | CRIT | Vuln | Encryption algorithms should be used with secure mode and padding scheme |  |
| `S5547` | CRIT | Vuln | Cipher algorithms should be robust |  |
| `S5659` | CRIT | Vuln | JWT should be signed and verified with strong cipher algorithms |  |
| `S5852` | CRIT | Vuln | Regular expressions should not cause catastrophic backtracking |  |
| `S5876` | CRIT | Vuln | A new session should be created during user authentication |  |
| `S6281` | CRIT | Vuln | Amazon S3 bucket public access should be fully blocked |  |
| `S6317` | CRIT | Vuln | AWS IAM policies should limit the scope of permissions given |  |
| `S2068` | MAJO | Vuln | Credentials should not be hard-coded | `passwordWords` = `password,pwd,passwd,passphrase` |
| `S2077` | MAJO | Vuln | SQL queries should not be dynamically formatted |  |
| `S2245` | MAJO | Vuln | Pseudorandom number generators (PRNGs) should not be used in security contexts |  |
| `S2612` | MAJO | Vuln | File permissions should not be set to world-accessible values |  |
| `S5122` | MAJO | Vuln | Cross-Origin Resource Sharing (CORS) policy should be restricted to trusted origins |  |
| `S5247` | MAJO | Vuln | Auto-escaping in HTML template engines should not be disabled |  |
| `S5693` | MAJO | Vuln | HTTP request content length should be limited | `standardSizeLimit` = `2000000`<br>`fileUploadSizeLimit` = `8000000` |
| `S6275` | MAJO | Vuln | EBS volumes should be encrypted |  |
| `S6303` | MAJO | Vuln | Amazon RDS resources should be encrypted at rest |  |
| `S6308` | MAJO | Vuln | OpenSearch domains should have encryption at rest enabled |  |
| `S6319` | MAJO | Vuln | SageMaker notebook instances should be encrypted at rest |  |
| `S6330` | MAJO | Vuln | SQS queues should be encrypted |  |
| `S6332` | MAJO | Vuln | Amazon EFS file systems should be encrypted |  |
| `S7790` | MAJO | Vuln | Templates should not be constructed dynamically |  |
| `S2092` | MINO | Vuln | Cookies should have the "secure" flag |  |
| `S3330` | MINO | Vuln | Cookies should have the "HttpOnly" flag |  |
| `S4036` | MINO | Vuln | OS commands should not rely on PATH resolution |  |
| `S4507` | MINO | Vuln | Debugging features should not be enabled in production |  |
| `S5148` | MINO | Vuln | Opened windows should not have access to the originating page |  |
| `S5332` | MINO | Vuln | Clear-text protocols should not be used |  |
| `S5689` | MINO | Vuln | Web application technologies should not disclose version information |  |
| `S5725` | MINO | Vuln | Remote artifacts should not be used without integrity checks |  |
| `S5728` | MINO | Vuln | Content security policy fetch directives should not be disabled |  |
| `S5734` | MINO | Vuln | Browsers should not be allowed to perform MIME type sniffing |  |
| `S5736` | MINO | Vuln | HTTP Referrer-Policy should not be set to an unsafe value |  |
| `S5739` | MINO | Vuln | HTTP Strict-Transport-Security policy should not be disabled |  |
| `S6249` | MINO | Vuln | S3 buckets should enforce HTTPS-only access |  |
| `S6252` | MINO | Vuln | Amazon S3 buckets should have versioning enabled |  |
| `S6321` | MINO | Vuln | Administration services access should be restricted to specific IP addresses |  |
| `S6327` | MINO | Vuln | Amazon SNS topics should be encrypted at rest |  |
| `S8441` | MINO | Vuln | Static Assets should not serve session cookies |  |
| `S8479` | MINO | Vuln | DOMPurify configuration should not be bypassable |  |

## React, JSX y hooks

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S1534` | MAJO | Bug | Member names should not be duplicated within a class or object literal |  |
| `S5254` | MAJO | Smell | HTML elements should have a valid language attribute |  |
| `S5257` | MAJO | Smell | HTML "<table>" should not be used for layout purposes |  |
| `S6435` | MAJO | Bug | React "render" functions should return a value |  |
| `S6438` | MAJO | Bug | Comments inside JSX expressions should be enclosed in curly braces |  |
| `S6439` | MAJO | Bug | React components should not render non-boolean condition values |  |
| `S6440` | MAJO | Bug | React Hooks should be properly called |  |
| `S6441` | MAJO | Smell | Unused methods of React components should be removed |  |
| `S6442` | MAJO | Bug | React's useState hook should not be used directly in the render function or body of a component |  |
| `S6443` | MAJO | Bug | React state setter function should not be called with its matching state variable |  |
| `S6477` | MAJO | Smell | JSX list components should have a key property |  |
| `S6478` | MAJO | Smell | React components should not be nested | `allowAsProps` = `false` |
| `S6479` | MAJO | Smell | JSX list components should not use array indexes as key |  |
| `S6481` | MAJO | Smell | React Context Provider values should have stable identities |  |
| `S6486` | MAJO | Smell | JSX list components keys should match up between renders |  |
| `S6746` | MAJO | Smell | In React "this.state" should not be mutated directly |  |
| `S6747` | MAJO | Smell | JSX elements should not use unknown properties and attributes |  |
| `S6748` | MAJO | Smell | React "children" should not be passed as prop |  |
| `S6750` | MAJO | Smell | The return value of "ReactDOM.render" should not be used |  |
| `S6756` | MAJO | Bug | "setState" should use a callback when referencing the previous state |  |
| `S6757` | MAJO | Bug | "this" should not be used in functional components |  |
| `S6761` | MAJO | Bug | "children" and "dangerouslySetInnerHTML" should not be used together |  |
| `S6763` | MAJO | Smell | "shouldComponentUpdate" should not be defined when extending "React.PureComponent" |  |
| `S6772` | MAJO | Smell | Spacing between inline elements should be explicit |  |
| `S6788` | MAJO | Smell | React's "findDOMNode" should not be used |  |
| `S6789` | MAJO | Smell | React's "isMounted" should not be used |  |
| `S6790` | MAJO | Smell | String references should not be used |  |
| `S6791` | MAJO | Smell | React legacy lifecycle methods should not be used |  |
| `S6793` | MAJO | Smell | ARIA properties in DOM elements should have valid values |  |
| `S6807` | MAJO | Smell | DOM elements with ARIA roles should have the required properties |  |
| `S6811` | MAJO | Smell | DOM elements with ARIA role should only have supported properties |  |
| `S6819` | MAJO | Smell | Prefer tag over ARIA role |  |
| `S6821` | MAJO | Smell | DOM elements with ARIA roles should have a valid non-abstract role |  |
| `S6822` | MAJO | Smell | No redundant ARIA role |  |
| `S6823` | MAJO | Smell | DOM elements with the `aria-activedescendant` property should be accessible via the tab key |  |
| `S6824` | MAJO | Smell | No ARIA role or property for unsupported DOM elements |  |
| `S6825` | MAJO | Smell | Focusable elements should not have "aria-hidden" attribute |  |
| `S6840` | MAJO | Smell | DOM elements should use the "autocomplete" attribute correctly |  |
| `S6841` | MAJO | Smell | "tabIndex" values should be 0 or -1 |  |
| `S6842` | MAJO | Smell | Non-interactive DOM elements should not have interactive ARIA roles |  |
| `S6843` | MAJO | Smell | Interactive DOM elements should not have non-interactive ARIA roles |  |
| `S6844` | MAJO | Smell | Anchor tags should not be used as buttons |  |
| `S6845` | MAJO | Smell | Non-interactive DOM elements should not have the `tabindex` attribute |  |
| `S6846` | MAJO | Smell | DOM elements should not use the "accesskey" property |  |
| `S6847` | MAJO | Smell | Non-interactive elements shouldn't have event handlers |  |
| `S6848` | MAJO | Smell | Non-interactive DOM elements should not have an interactive handler |  |
| `S6850` | MAJO | Smell | Heading elements should have accessible content |  |
| `S6851` | MAJO | Smell | Images should have a non-redundant alternate description |  |
| `S6852` | MAJO | Smell | Elements with an interactive role should support focus |  |
| `S6853` | MAJO | Smell | Label elements should have a text label and an associated control |  |
| `S1077` | MINO | Smell | Image, area, button with image and object elements should have an alternative text |  |
| `S1082` | MINO | Bug | Mouse events should have corresponding keyboard events |  |
| `S1090` | MINO | Smell | iFrames must have a title |  |
| `S4084` | MINO | Smell | Media elements should have captions |  |
| `S5264` | MINO | Smell | "<object>" tags should provide an alternative content |  |
| `S6749` | MINO | Smell | Redundant JSX fragments should be removed |  |
| `S6754` | MINO | Smell | The return value of "useState" should be destructured and named symmetrically |  |
| `S6767` | MINO | Smell | Unused React typed props should be removed |  |
| `S6770` | MINO | Smell | User-defined JSX components should use Pascal case |  |
| `S6775` | MINO | Smell | All "defaultProps" should have non-required PropTypes |  |
| `S6827` | MINO | Smell | Anchors should contain accessible content |  |
| `S6957` | MINO | Smell | Deprecated React APIs should not be used |  |

## Accesibilidad (WCAG / a11y)

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S5260` | CRIT | Bug | Table cells should reference their headers |  |
| `S5256` | MAJO | Bug | Tables should have headers |  |

## Pruebas automatizadas

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2187` | BLOC | Smell | Test files should contain at least one test case |  |
| `S2699` | BLOC | Smell | Tests should include assertions |  |
| `S2970` | BLOC | Smell | Assertions should be complete |  |
| `S5845` | CRIT | Bug | Assertions comparing incompatible types should not be made |  |
| `S6079` | CRIT | Smell | Tests should not execute any code after "done()" is called |  |
| `S8780` | CRIT | Bug | Async test assertions should be awaited or returned |  |
| `S1607` | MAJO | Smell | Tests should not be skipped without providing a reason |  |
| `S2925` | MAJO | Smell | Fixed waits should not be used in tests |  |
| `S3415` | MAJO | Smell | Assertion arguments should be passed in the correct order |  |
| `S5863` | MAJO | Bug | Assertions should not be given twice the same argument |  |
| `S5914` | MAJO | Smell | Assertions should not be trivially true |  |
| `S5958` | MAJO | Smell | Tests should check which exception is thrown |  |
| `S5973` | MAJO | Smell | Tests should be stable |  |
| `S5976` | MAJO | Smell | Similar tests should be grouped in a single Parameterized test |  |
| `S6080` | MAJO | Bug | Disabling Mocha timeouts should be explicit |  |
| `S6092` | MAJO | Smell | Chai assertions should have only one reason to succeed |  |
| `S6426` | MAJO | Bug | Exclusive tests should not be committed to version control |  |
| `S8754` | MAJO | Smell | Test titles should be unique within the same suite |  |
| `S8781` | MAJO | Smell | Test and suite titles should not be empty or whitespace-only |  |
| `S8782` | MAJO | Smell | Lifecycle hooks should not be interleaved with test cases or nested suites |  |
| `S8783` | MAJO | Smell | Forced browser interactions should not bypass actionability checks |  |
| `S8784` | MAJO | Smell | Assertions should be placed inside test cases or hooks |  |
| `S8785` | MAJO | Bug | Tests should not be registered asynchronously in suite callbacks |  |
| `S5906` | MINO | Smell | The most specific assertion should be used |  |

## Expresiones regulares

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S5843` | MAJO | Smell | Regular expressions should not be too complicated | `threshold` = `20` |
| `S5850` | MAJO | Bug | Alternatives in regular expressions should be grouped when used with anchors |  |
| `S5860` | MAJO | Smell | Names of regular expressions named groups should be used |  |
| `S5868` | MAJO | Bug | Unicode Grapheme Clusters should be avoided inside regex character classes |  |
| `S5869` | MAJO | Smell | Character classes in regular expressions should not contain the same character twice |  |
| `S6019` | MAJO | Smell | Reluctant quantifiers in regular expressions should be followed by an expression that can't match the empty string |  |
| `S6035` | MAJO | Smell | Single-character alternations in regular expressions should be replaced with character classes |  |
| `S6323` | MAJO | Bug | Alternation in regular expressions should not contain empty alternatives |  |
| `S6324` | MAJO | Bug | Regular expressions should not contain control characters |  |
| `S6326` | MAJO | Smell | Regular expressions should not contain multiple spaces |  |
| `S6328` | MAJO | Bug | Replacement strings should reference existing regular expression groups |  |
| `S6331` | MAJO | Smell | Regular expressions should not contain empty groups |  |
| `S6351` | MAJO | Bug | Regular expressions with the global flag should be used with caution |  |
| `S6397` | MAJO | Smell | Character classes in regular expressions should not contain only one character |  |
| `S8786` | MAJO | Smell | Regular expressions should not cause non-linear backtracking |  |
| `S6325` | MINO | Smell | Regular expression literals should be used when possible |  |
| `S6353` | MINO | Smell | Regular expression quantifiers and character classes should be used concisely |  |
| `S6594` | MINO | Smell | "RegExp.exec()" should be preferred over "String.match()" |  |

## Bugs y fiabilidad

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2189` | BLOC | Bug | Loops should not be infinite |  |
| `S3796` | BLOC | Bug | Callbacks of array methods should have return statements |  |
| `S1143` | CRIT | Bug | Jump statements should not occur in "finally" blocks |  |
| `S2871` | CRIT | Bug | "Array.prototype.sort()" and "Array.prototype.toSorted()" should use a compare function |  |
| `S3785` | CRIT | Bug | "in" should not be used with primitive types |  |
| `S3812` | CRIT | Bug | Parentheses should be used when negating "in" and "instanceof" operations |  |
| `S3834` | CRIT | Bug | "new" operator should not be used with Symbol and BigInt |  |
| `S3854` | CRIT | Bug | "super()" should be invoked appropriately |  |
| `S4125` | CRIT | Bug | "typeof" expressions should only be compared to valid values |  |
| `S4275` | CRIT | Bug | Getters and setters should access the expected fields | `allowImplicit` = `false` |
| `S5856` | CRIT | Bug | Regular expressions should be syntactically valid |  |
| `S6958` | CRIT | Bug | Literals should not be used as functions |  |
| `S7725` | CRIT | Bug | Getters and setters should not recursively access the same property |  |
| `S930` | CRIT | Bug | Function calls should not pass extra arguments |  |
| `S1244` | MAJO | Bug | Floating point numbers should not be tested for equality |  |
| `S1529` | MAJO | Bug | Bitwise operators should not be used in boolean contexts |  |
| `S1536` | MAJO | Bug | Function argument names should be unique |  |
| `S1656` | MAJO | Bug | Variables should not be self-assigned |  |
| `S1751` | MAJO | Bug | Loops with at most one iteration should be refactored |  |
| `S1763` | MAJO | Bug | All code should be reachable |  |
| `S1764` | MAJO | Bug | Identical expressions should not be used on both sides of a binary operator |  |
| `S1848` | MAJO | Bug | Objects should not be created to be dropped immediately without being used |  |
| `S1862` | MAJO | Bug | "if/else if" chains and "switch" cases should not have the same condition |  |
| `S2123` | MAJO | Bug | Values should not be uselessly incremented |  |
| `S2137` | MAJO | Bug | Special identifiers should not be bound or assigned |  |
| `S2201` | MAJO | Bug | Return values from functions without side effects should not be ignored |  |
| `S2251` | MAJO | Bug | A "for" loop update clause should move the counter in the right direction |  |
| `S2259` | MAJO | Bug | Properties of variables with "null" or "undefined" values should not be accessed |  |
| `S2432` | MAJO | Bug | Setters should not return values |  |
| `S2639` | MAJO | Bug | Empty character classes should not be used |  |
| `S2688` | MAJO | Bug | "NaN" should not be used in comparisons |  |
| `S2757` | MAJO | Bug | Non-existent operators '=+', '=-' and '=!' should not be used |  |
| `S2999` | MAJO | Bug | "new" should only be used with functions and classes | `considerJSDoc` = `false` |
| `S3403` | MAJO | Bug | Strict equality operators should not be used with dissimilar types |  |
| `S3500` | MAJO | Bug | "const" variables should not be reassigned |  |
| `S3531` | MAJO | Bug | Generators should explicitly "yield" a value |  |
| `S3616` | MAJO | Bug | Comma and logical OR operators should not be used in switch cases |  |
| `S3699` | MAJO | Bug | The return value of void functions should not be used |  |
| `S3799` | MAJO | Bug | Destructuring patterns should not be empty |  |
| `S3923` | MAJO | Bug | All branches in a conditional structure should not have exactly the same implementation |  |
| `S3981` | MAJO | Bug | Collection size and array length comparisons should make sense |  |
| `S3984` | MAJO | Bug | Errors should not be created without being thrown |  |
| `S4143` | MAJO | Bug | Collection elements should not be replaced unconditionally |  |
| `S4822` | MAJO | Bug | Promise rejections should not be caught by "try" blocks |  |
| `S6523` | MAJO | Bug | Optional chaining should not be used if returning "undefined" throws an error |  |
| `S6534` | MAJO | Bug | Numbers should not lose precision |  |
| `S6544` | MAJO | Bug | Promises should not be misused |  |
| `S6638` | MAJO | Bug | Binary expressions should not always return the same value |  |
| `S6959` | MAJO | Bug | "Array.reduce()" calls should include an initial value |  |
| `S7727` | MAJO | Bug | Function references should not be passed directly to iterator methods |  |
| `S7739` | MAJO | Bug | Objects should not have a "then" property |  |
| `S905` | MAJO | Bug | Non-empty statements should change control flow or have at least one side-effect |  |
| `S1226` | MINO | Bug | Initial values of parameters, caught exceptions, and loop variables should not be ignored |  |
| `S1321` | MINO | Bug | "with" statements should not be used |  |
| `S3001` | MINO | Bug | "delete" should be used only with object properties |  |
| `S4158` | MINO | Bug | Empty collections should not be accessed or iterated |  |
| `S5842` | MINO | Bug | Repeated patterns in regular expressions should not match the empty string |  |
| `S7733` | MINO | Bug | HTTP GET and HEAD requests should not include a request body |  |
| `S7736` | MINO | Bug | Negated expressions should not be used in equality checks |  |

## Complejidad, tamaño y diseño

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2004` | CRIT | Smell | Functions should not be nested too deeply | `max` = `4` |
| `S3776` | CRIT | Smell | Cognitive Complexity of functions should not be too high | `threshold` = `15` |
| `S107` | MAJO | Smell | Functions should not have too many parameters | `maximumFunctionParameters` = `7` |
| `S1479` | MAJO | Smell | "switch" statements should not have too many "case" clauses | `maximum` = `30` |
| `S1871` | MAJO | Smell | Two branches in a conditional structure should not have exactly the same implementation |  |
| `S2301` | MAJO | Smell | Methods should not contain selector parameters |  |
| `S3696` | MAJO | Smell | Literals should not be thrown |  |
| `S4624` | MAJO | Smell | Template literals should not be nested |  |

## Rendimiento

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S7721` | MAJO | Smell | Functions should be moved to the highest possible scope |  |
| `S7774` | MAJO | Smell | Methods should be accessed from prototypes, not instances |  |
| `S7742` | MINO | Smell | Polyfills should not be used when native support is available in target environments |  |
| `S7747` | MINO | Smell | Spread syntax should not be used unnecessarily |  |
| `S7750` | MINO | Smell | Array methods ".find()" and ".findLast()" should be preferred over ".filter()" for single element retrieval |  |
| `S7752` | MINO | Smell | Array methods ".map().flat()" should be replaced with ".flatMap()" |  |
| `S7753` | MINO | Smell | "indexOf()" and "lastIndexOf()" should be used instead of "findIndex()" and "findLastIndex()" for simple equality searches |  |
| `S7754` | MINO | Smell | Use ".some()" instead of ".filter().length" checks or ".find()" for existence testing |  |
| `S7755` | MINO | Smell | Complex index access patterns should be replaced with ".at()" method |  |
| `S7759` | MINO | Smell | Use "Date.now()" instead of creating Date objects to get current timestamp |  |
| `S7769` | MINO | Smell | Modern Math APIs should be used instead of legacy mathematical expressions |  |
| `S7770` | MINO | Smell | Wrapper functions around built-in type conversion functions should be avoided |  |
| `S7771` | MINO | Smell | Negative indices should be used instead of length calculations |  |
| `S7776` | MINO | Smell | Arrays used only for existence checks should be Sets |  |
| `S7777` | MINO | Smell | Set size should be accessed directly instead of converting to array first |  |
| `S7778` | MINO | Smell | Multiple consecutive calls to methods that accept multiple arguments should be combined |  |
| `S7784` | MINO | Smell | "structuredClone()" should be used instead of other deep cloning methods |  |
| `S8927` | MINO | Smell | Default imports from modular utility libraries should not be used |  |

## Código muerto y redundante

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S1854` | MAJO | Smell | Unused assignments should be removed |  |
| `S2589` | MAJO | Smell | Boolean expressions should not be gratuitous |  |
| `S4030` | MAJO | Smell | Collection contents should be used |  |
| `S4165` | MAJO | Smell | Assignments should not be redundant |  |
| `S1125` | MINO | Smell | Boolean literals should not be used in comparisons |  |
| `S1126` | MINO | Smell | Return of boolean expressions should not be wrapped into an "if-then-else" statement |  |
| `S1128` | MINO | Smell | Unnecessary imports should be removed |  |
| `S1264` | MINO | Smell | A "while" loop should be used instead of a "for" loop |  |
| `S1481` | MINO | Smell | Unused local variables and functions should be removed |  |
| `S2094` | MINO | Smell | Classes should not be empty |  |
| `S2737` | MINO | Smell | "catch" clauses should do more than rethrow |  |
| `S3626` | MINO | Smell | Jump statements should not be redundant |  |
| `S4138` | MINO | Smell | "for of" should be used with Iterables |  |
| `S7787` | MINO | Smell | Import and export statements should not have empty specifier lists |  |

## Legibilidad, convenciones y estilo

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S1219` | BLOC | Smell | "switch" statements should not contain non-case labels |  |
| `S128` | BLOC | Smell | Switch cases should end with an unconditional "break" statement |  |
| `S1314` | BLOC | Smell | Octal values should not be used |  |
| `S1527` | BLOC | Smell | Future reserved words should not be used as identifiers |  |
| `S2703` | BLOC | Smell | Variables should be declared explicitly |  |
| `S3516` | BLOC | Smell | Function returns should not be invariant |  |
| `S1186` | CRIT | Smell | Functions should not be empty |  |
| `S1994` | CRIT | Smell | "for" loop increment clauses should modify the loops' counters |  |
| `S2430` | CRIT | Smell | Constructor names should start with an upper case letter |  |
| `S3504` | CRIT | Smell | Variables should be declared with "let" or "const" |  |
| `S3735` | CRIT | Smell | "void" should not be used |  |
| `S3972` | CRIT | Smell | Conditionals should start on new lines |  |
| `S4123` | CRIT | Smell | "await" should only be used with promises |  |
| `S4524` | CRIT | Smell | "default" clauses should be last |  |
| `S6859` | CRIT | Smell | Imports should not use absolute paths |  |
| `S6861` | CRIT | Smell | Mutable variables should not be exported |  |
| `S7059` | CRIT | Smell | Constructors should not contain asynchronous operations |  |
| `S7783` | CRIT | Smell | "trimLeft()" and "trimRight()" should be replaced with "trimStart()" and "trimEnd()" |  |
| `S888` | CRIT | Smell | Equality operators should not be used in "for" loop termination conditions |  |
| `S1068` | MAJO | Smell | Unused private class members should be removed |  |
| `S108` | MAJO | Smell | Nested blocks of code should not be left empty |  |
| `S1119` | MAJO | Smell | Labels should not be used |  |
| `S1121` | MAJO | Smell | Assignments should not be made from within sub-expressions |  |
| `S1134` | MAJO | Smell | Track uses of "FIXME" tags |  |
| `S1439` | MAJO | Smell | Only "while", "do", "for" and "switch" statements should be labelled |  |
| `S1515` | MAJO | Smell | Functions should not be defined inside loops |  |
| `S1788` | MAJO | Smell | Function parameters with default values should be last |  |
| `S2234` | MAJO | Smell | Parameters should be passed in the correct order |  |
| `S2310` | MAJO | Smell | Loop counters should not be assigned within the loop body |  |
| `S2392` | MAJO | Smell | Variables should be used in the blocks where they are declared |  |
| `S2681` | MAJO | Smell | Multiline blocks should be enclosed in curly braces |  |
| `S2685` | MAJO | Smell | "arguments.caller" and "arguments.callee" should not be used |  |
| `S2692` | MAJO | Smell | "indexOf" checks should not be for positive numbers |  |
| `S2814` | MAJO | Smell | Variables and functions should not be redeclared |  |
| `S2870` | MAJO | Smell | "delete" should not be used on arrays |  |
| `S3358` | MAJO | Smell | Ternary operators should not be nested |  |
| `S3579` | MAJO | Smell | Array indexes should be numeric |  |
| `S3686` | MAJO | Smell | Functions should be called consistently with or without "new" |  |
| `S3782` | MAJO | Smell | Arguments to built-in functions should match documented types |  |
| `S3800` | MAJO | Smell | Functions should always return the same type |  |
| `S4043` | MAJO | Smell | Array-mutating methods should not be used misleadingly |  |
| `S4140` | MAJO | Smell | Sparse arrays should not be created with extra commas |  |
| `S4144` | MAJO | Smell | Functions should not have identical implementations |  |
| `S4619` | MAJO | Smell | "in" should not be used on arrays |  |
| `S4634` | MAJO | Smell | Shorthand promises should be used |  |
| `S6522` | MAJO | Smell | Import variables should not be reassigned |  |
| `S6535` | MAJO | Smell | Unnecessary character escapes should be removed |  |
| `S6557` | MAJO | Smell | Ends of strings should be checked with "startsWith()" and "endsWith()" |  |
| `S6582` | MAJO | Smell | Optional chaining should be preferred |  |
| `S6627` | MAJO | Smell | Users should not use internal APIs |  |
| `S6643` | MAJO | Smell | Prototypes of builtin objects should not be modified |  |
| `S6657` | MAJO | Smell | Octal escape sequences should not be used |  |
| `S6660` | MAJO | Smell | If statements should not be the only statement in else blocks |  |
| `S6661` | MAJO | Smell | Object spread syntax should be used instead of "Object.assign" |  |
| `S6666` | MAJO | Smell | Spread syntax should be used instead of "apply()" |  |
| `S6671` | MAJO | Smell | Literals should not be used for promise rejection |  |
| `S6676` | MAJO | Smell | Calls to ".call()" and ".apply()" methods should not be redundant |  |
| `S6679` | MAJO | Smell | "Number.isNaN()" should be used to check for "NaN" value |  |
| `S6836` | MAJO | Smell | "case" and "default" clauses should not contain lexical declarations |  |
| `S7060` | MAJO | Smell | Module should not import itself |  |
| `S7724` | MAJO | Smell | ESLint disable comments should specify which rules to disable |  |
| `S7740` | MAJO | Smell | Variables should not be assigned the value of "this" |  |
| `S7746` | MAJO | Smell | Promise.resolve() and Promise.reject() should not be used in async functions or promise callbacks |  |
| `S7760` | MAJO | Smell | Default parameters should be used instead of reassigning parameters with literal fallback values |  |
| `S7761` | MAJO | Smell | Data attributes should be accessed using ".dataset" |  |
| `S7762` | MAJO | Smell | DOM nodes should be removed using "remove()" instead of "removeChild()" |  |
| `S7767` | MAJO | Smell | Bitwise operators should not be used to truncate numbers |  |
| `S7768` | MAJO | Smell | Modern DOM manipulation methods should be used instead of legacy alternatives |  |
| `S7785` | MAJO | Smell | Top-level await should be preferred over promise chains and async wrappers |  |
| `S878` | MAJO | Smell | Comma operator should not be used |  |
| `S8932` | MAJO | Smell | Lodash and Underscore.js `memoize` calls on functions with multiple parameters should use an explicit cache key function |  |
| `S8951` | MAJO | Smell | Vue component props should not be mutated directly |  |
| `S8961` | MAJO | Smell | Vue component events should be explicitly declared |  |
| `S101` | MINO | Smell | Class names should comply with a naming convention | `format` = `^\$?[A-Z][a-zA-Z0-9]*$` |
| `S1199` | MINO | Smell | Nested code blocks should not be used |  |
| `S1301` | MINO | Smell | "if" statements should be preferred over "switch" when simpler |  |
| `S1313` | MINO | Smell | IP addresses should not be hardcoded |  |
| `S1472` | MINO | Smell | Function call arguments should not start on new lines |  |
| `S1516` | MINO | Smell | Multiline string literals should not be used |  |
| `S1533` | MINO | Smell | Wrapper objects should not be used for primitive types |  |
| `S1874` | MINO | Smell | Deprecated APIs should not be used |  |
| `S1940` | MINO | Smell | Boolean checks should not be inverted |  |
| `S2486` | MINO | Smell | Exceptions should not be ignored |  |
| `S2990` | MINO | Smell | The global "this" object should not be used |  |
| `S3863` | MINO | Smell | Imports from the same module should be merged |  |
| `S6509` | MINO | Smell | Extra boolean casts should be removed |  |
| `S6551` | MINO | Smell | Objects and classes converted or coerced to strings should define a "toString()" method |  |
| `S6635` | MINO | Smell | Constructors should not return values |  |
| `S6637` | MINO | Smell | Unnecessary calls to ".bind()" should not be used |  |
| `S6644` | MINO | Smell | Ternary operator should not be used instead of simpler alternatives |  |
| `S6645` | MINO | Smell | Variables should not be initialized to undefined |  |
| `S6647` | MINO | Smell | Unnecessary constructors should be removed |  |
| `S6650` | MINO | Smell | Renaming import, export, and destructuring assignments should not be to the same name |  |
| `S6653` | MINO | Smell | Use Object.hasOwn static method instead of hasOwnProperty |  |
| `S6654` | MINO | Smell | __proto__ property should not be used |  |
| `S7718` | MINO | Smell | Error parameters in catch clauses should follow a consistent naming convention | `ignore` = `^(e|ex)$,[eE][xX][cC][eE][pP][tT][iI][oO][nN]$,[eE][rR][rR]$,^_,^\w\$\d+$,^[cC][aA][uU][sS][eE]$,^[rR][eE][aA][sS][oO][nN]$` |
| `S7719` | MINO | Smell | Date objects should be cloned directly without calling "getTime()" |  |
| `S7720` | MINO | Smell | Ternary expressions in array spreads should use consistent types |  |
| `S7722` | MINO | Smell | Built-in error objects should have meaningful messages |  |
| `S7723` | MINO | Smell | Built-in constructors should be called consistently with or without "new" |  |
| `S7726` | MINO | Smell | Default exports should be named |  |
| `S7729` | MINO | Smell | Array method callbacks should not use the "thisArg" parameter |  |
| `S7732` | MINO | Smell | "instanceof" should not be used with built-in objects |  |
| `S7734` | MINO | Smell | Default imports and exports should use the dedicated syntax |  |
| `S7737` | MINO | Smell | Objects should not be used as default parameters |  |
| `S7738` | MINO | Smell | Single-element arrays should not be passed to Promise methods |  |
| `S7741` | MINO | Smell | "typeof" should not be used to check for "undefined" |  |
| `S7743` | MINO | Smell | Immediately invoked arrow functions with parenthesized expressions should be avoided |  |
| `S7744` | MINO | Smell | Unnecessary fallback objects should not be used when spreading in object literals |  |
| `S7745` | MINO | Smell | Array length checks should not be used before "some()" and "every()" calls |  |
| `S7749` | MINO | Smell | Numeric literals should use consistent digit grouping with separators |  |
| `S7751` | MINO | Smell | Array flattening should use the native "flat()" method |  |
| `S7756` | MINO | Smell | Modern Blob methods should be used instead of FileReader |  |
| `S7757` | MINO | Smell | Class properties should be declared as fields rather than assigned in constructors |  |
| `S7758` | MINO | Smell | Unicode-aware string methods should be used for proper character handling |  |
| `S7763` | MINO | Smell | Re-exports should use "export...from" syntax |  |
| `S7765` | MINO | Smell | Existence checks should use ".includes()" instead of ".indexOf()" or ".lastIndexOf()" |  |
| `S7766` | MINO | Smell | Ternary expressions should be replaced with "Math.min()" or "Math.max()" for simple comparisons |  |
| `S7772` | MINO | Smell | Node.js built-in modules should be imported using the "node:" protocol |  |
| `S7773` | MINO | Smell | Number static methods and properties should be preferred over global equivalents |  |
| `S7780` | MINO | Smell | String literals with escaped backslashes should use `String.raw` template literals |  |
| `S7781` | MINO | Smell | Strings should use "replaceAll()" instead of "replace()" with global regex |  |
| `S7786` | MINO | Smell | Generic "Error" should be "TypeError" when thrown after type checking |  |
| `S8907` | MINO | Smell | Native APIs should be preferred over Lodash and Underscore.js methods |  |
| `S8950` | MINO | Smell | Vue props with a default value should not be required |  |
| `S8957` | MINO | Smell | Vue component props should declare a type |  |
