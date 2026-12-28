# Catálogo de reglas — C# / .NET

Perfil **SonarQubeQAS** · lenguaje `cs` · **323 reglas activas**.

Cada regla se documenta en profundidad en `https://rules.sonarsource.com/csharp/RSPEC-<numero>/` (por ejemplo S3776 → `https://rules.sonarsource.com/csharp/RSPEC-3776/`). Consulta esa URL solo cuando el título no baste para entender qué exige la regla.

| Severidad | Reglas |
|---|---|
| BLOCKER | 29 |
| CRITICAL | 62 |
| MAJOR | 140 |
| MINOR | 90 |
| INFO | 2 |

## Índice

- [Seguridad y datos sensibles](#seguridad-y-datos-sensibles) — 34 reglas
- [Async / await y concurrencia](#async--await-y-concurrencia) — 11 reglas
- [ASP.NET y web](#aspnet-y-web) — 11 reglas
- [Logging](#logging) — 13 reglas
- [Pruebas automatizadas](#pruebas-automatizadas) — 9 reglas
- [Manejo de excepciones](#manejo-de-excepciones) — 11 reglas
- [Expresiones regulares](#expresiones-regulares) — 1 reglas
- [Bugs y fiabilidad](#bugs-y-fiabilidad) — 65 reglas
- [Complejidad, tamaño y diseño de API](#complejidad-tamaño-y-diseño-de-api) — 19 reglas
- [Rendimiento](#rendimiento) — 16 reglas
- [Código muerto y redundante](#código-muerto-y-redundante) — 25 reglas
- [Legibilidad, convenciones y estilo](#legibilidad-convenciones-y-estilo) — 108 reglas

## Seguridad y datos sensibles

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2115` | BLOC | Vuln | A secure password should be used when connecting to a database |  |
| `S2755` | BLOC | Vuln | XML parsers should not be vulnerable to XXE attacks |  |
| `S6418` | BLOC | Vuln | Secrets should not be hard-coded | `secretWords` = `api[_\-]?key, auth, credential, secret, token`<br>`randomnessSensibility` = `3` |
| `S2257` | CRIT | Vuln | Custom cryptographic algorithms should not be used |  |
| `S4423` | CRIT | Vuln | Weak SSL/TLS protocols should not be used |  |
| `S4426` | CRIT | Vuln | Cryptographic keys should be robust |  |
| `S4433` | CRIT | Vuln | LDAP connections should be authenticated |  |
| `S4502` | CRIT | Vuln | CSRF protections should not be disabled |  |
| `S4790` | CRIT | Vuln | Weak hashing algorithms should not be used |  |
| `S4830` | CRIT | Vuln | Server certificates should be verified during SSL/TLS connections |  |
| `S5344` | CRIT | Vuln | Passwords should not be stored in plaintext or with a fast hashing algorithm |  |
| `S5443` | CRIT | Vuln | Temporary files should not be created in publicly writable directories |  |
| `S5445` | CRIT | Vuln | Insecure temporary file creation methods should not be used |  |
| `S5542` | CRIT | Vuln | Encryption algorithms should be used with secure mode and padding scheme |  |
| `S5547` | CRIT | Vuln | Cipher algorithms should be robust |  |
| `S5659` | CRIT | Vuln | JWT should be signed and verified with strong cipher algorithms |  |
| `S2068` | MAJO | Vuln | Credentials should not be hard-coded | `credentialWords` = `password, passwd, pwd, passphrase` |
| `S2077` | MAJO | Vuln | SQL queries should not be dynamically formatted |  |
| `S2245` | MAJO | Vuln | Pseudorandom number generators (PRNGs) should not be used in security contexts |  |
| `S2612` | MAJO | Vuln | File permissions should not be set to world-accessible values |  |
| `S4211` | MAJO | Vuln | Members should not have conflicting transparency annotations |  |
| `S5122` | MAJO | Vuln | Cross-Origin Resource Sharing (CORS) policy should be restricted to trusted origins |  |
| `S5693` | MAJO | Vuln | HTTP request content length should be limited | `fileUploadSizeLimit` = `8388608` |
| `S5753` | MAJO | Vuln | ASP.NET Request Validation should not be disabled |  |
| `S5766` | MAJO | Vuln | Serializable objects should validate data during deserialization |  |
| `S6377` | MAJO | Vuln | XML signatures should be validated securely |  |
| `S6444` | MAJO | Hotspot | Regular expressions should be executed with a timeout |  |
| `S6640` | MAJO | Vuln | Unsafe code blocks should not be used |  |
| `S7039` | MAJO | Vuln | Content Security Policies should be restrictive |  |
| `S2092` | MINO | Vuln | Cookies should have the "secure" flag |  |
| `S3330` | MINO | Vuln | Cookies should have the "HttpOnly" flag |  |
| `S4036` | MINO | Vuln | OS commands should not rely on PATH resolution |  |
| `S4507` | MINO | Vuln | Debugging features should not be enabled in production |  |
| `S5332` | MINO | Vuln | Clear-text protocols should not be used |  |

## Async / await y concurrencia

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S3889` | BLOC | Bug | "Thread.Resume" and "Thread.Suspend" should not be used |  |
| `S6422` | BLOC | Smell | Calls to "async" methods should not be blocking in Azure Functions |  |
| `S2551` | CRIT | Bug | Shared resources should not be used for locking |  |
| `S2696` | CRIT | Smell | Instance members should not write to "static" fields |  |
| `S3998` | CRIT | Smell | Threads should not lock on objects with weak identity |  |
| `S4586` | CRIT | Bug | Non-async "Task/Task<T>" methods should not return null |  |
| `S5034` | CRIT | Smell | "ValueTask" should be consumed correctly |  |
| `S2445` | MAJO | Bug | Blocks should be synchronized on read-only fields |  |
| `S2996` | MAJO | Bug | "ThreadStatic" fields should not be initialized |  |
| `S3168` | MAJO | Bug | "async" methods should not return "void" |  |
| `S6966` | MAJO | Smell | Awaitable method should be used |  |

## ASP.NET y web

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S6967` | CRIT | Smell | ModelState.IsValid should be called in controller actions |  |
| `S6930` | MAJO | Bug | Backslash should be avoided in route templates |  |
| `S6931` | MAJO | Smell | ASP.NET controller actions should not have a route template starting with "/" |  |
| `S6932` | MAJO | Smell | Use model binding instead of reading raw request data |  |
| `S6934` | MAJO | Smell | A Route attribute should be added to the controller when a route template is specified at the action level |  |
| `S6960` | MAJO | Smell | Controllers should not have mixed responsibilities |  |
| `S6961` | MAJO | Smell | API Controllers should derive from ControllerBase instead of Controller |  |
| `S6962` | MAJO | Smell | You should pool HTTP connections with HttpClientFactory |  |
| `S6964` | MAJO | Smell | Value type property used as input in a controller action should be nullable, required or annotated with the JsonRequiredAttribute to avoid under-posting. |  |
| `S6965` | MAJO | Smell | REST API actions should be annotated with an HTTP verb attribute |  |
| `S6968` | MAJO | Smell | Actions that return a value should be annotated with ProducesResponseTypeAttribute containing the return type |  |

## Logging

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S6674` | CRIT | Bug | Log message template should be syntactically correct |  |
| `S2139` | MAJO | Smell | Exceptions should be either logged or rethrown but not both |  |
| `S2629` | MAJO | Smell | Logging templates should be constant |  |
| `S6673` | MAJO | Smell | Log message template placeholders should be in the right order |  |
| `S6677` | MAJO | Bug | Message template placeholders should be unique |  |
| `S6664` | MINO | Smell | The code block contains too many logging calls | `debugThreshold` = `4`<br>`errorThreshold` = `1`<br>`warningThreshold` = `1`<br>`informationThreshold` = `2` |
| `S6667` | MINO | Smell | Logging in a catch clause should pass the caught exception as a parameter. |  |
| `S6668` | MINO | Smell | Logging arguments should be passed to the correct parameter |  |
| `S6669` | MINO | Smell | Logger field or property name should comply with a naming convention | `format` = `^_?[Ll]og(ger)?$` |
| `S6670` | MINO | Smell | "Trace.Write" and "Trace.WriteLine" should not be used |  |
| `S6672` | MINO | Smell | Generic logger injection should match enclosing type |  |
| `S6675` | MINO | Smell | "Trace.WriteLineIf" should not be used with "TraceSwitch" levels |  |
| `S6678` | MINO | Smell | Use PascalCase for named placeholders |  |

## Pruebas automatizadas

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2187` | BLOC | Smell | Test classes should contain at least one test case |  |
| `S2699` | BLOC | Smell | Tests should include assertions |  |
| `S2970` | BLOC | Smell | Assertions should be complete |  |
| `S3433` | BLOC | Smell | Test method signatures should be correct |  |
| `S2701` | CRIT | Smell | Literal boolean values should not be used in assertions |  |
| `S1607` | MAJO | Smell | Tests should not be ignored |  |
| `S2925` | MAJO | Smell | "Thread.Sleep" should not be used in tests |  |
| `S3415` | MAJO | Smell | Assertion arguments should be passed in the correct order |  |
| `S3431` | MAJO | Smell | "[ExpectedException]" should not be used |  |

## Manejo de excepciones

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S1163` | CRIT | Smell | Exceptions should not be thrown in finally blocks |  |
| `S2291` | CRIT | Smell | Overflow checking should not be disabled for "Enumerable.Sum" |  |
| `S3871` | CRIT | Smell | Exception types should be "public" |  |
| `S112` | MAJO | Smell | General or reserved exceptions should never be thrown |  |
| `S1696` | MAJO | Smell | NullReferenceException should not be caught |  |
| `S2166` | MAJO | Smell | Classes named like "Exception" should extend "Exception" or a subclass |  |
| `S2372` | MAJO | Smell | Exceptions should not be thrown from property getters |  |
| `S3445` | MAJO | Smell | Exceptions should not be explicitly rethrown |  |
| `S3984` | MAJO | Bug | Exceptions should not be created without being thrown |  |
| `S2486` | MINO | Smell | Generic exceptions should not be ignored |  |
| `S2737` | MINO | Smell | "catch" clauses should do more than rethrow |  |

## Expresiones regulares

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S5856` | CRIT | Bug | Regular expressions should be syntactically valid |  |

## Bugs y fiabilidad

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S1048` | BLOC | Bug | Finalizers should not throw exceptions |  |
| `S2190` | BLOC | Bug | Loops and recursions should not be infinite |  |
| `S2275` | BLOC | Bug | Composite format strings should not lead to unexpected behavior at runtime |  |
| `S2857` | BLOC | Bug | SQL keywords should be delimited by whitespace |  |
| `S2930` | BLOC | Bug | "IDisposables" should be disposed |  |
| `S3464` | BLOC | Bug | Type inheritance should not be recursive |  |
| `S3869` | BLOC | Bug | "SafeHandle.DangerousGetHandle" should not be called |  |
| `S4159` | BLOC | Bug | Classes should implement their "ExportAttribute" interfaces |  |
| `S3449` | CRIT | Bug | Right operands of shift operators should be integers |  |
| `S4275` | CRIT | Bug | Getters and setters should access the expected fields |  |
| `S4277` | CRIT | Bug | "Shared" parts should not be created with "new" |  |
| `S4583` | CRIT | Bug | Calls to delegate's method "BeginInvoke" should be paired with calls to "EndInvoke" |  |
| `S1244` | MAJO | Bug | Floating point numbers should not be tested for equality |  |
| `S1656` | MAJO | Bug | Variables should not be self-assigned |  |
| `S1751` | MAJO | Bug | Loops with at most one iteration should be refactored |  |
| `S1764` | MAJO | Bug | Identical expressions should not be used on both sides of operators |  |
| `S1848` | MAJO | Bug | Objects should not be created to be dropped immediately without being used |  |
| `S1862` | MAJO | Bug | Related "if/else if" statements should not have the same condition |  |
| `S2114` | MAJO | Bug | Collections should not be passed as arguments to their own methods |  |
| `S2123` | MAJO | Bug | Values should not be uselessly incremented |  |
| `S2201` | MAJO | Bug | Methods without side effects should not have their return values ignored |  |
| `S2225` | MAJO | Bug | "ToString()" method should not return null |  |
| `S2251` | MAJO | Bug | A "for" loop update clause should move the counter in the right direction |  |
| `S2252` | MAJO | Bug | For-loop conditions should be true at least once |  |
| `S2688` | MAJO | Bug | "NaN" should not be used in comparisons |  |
| `S2757` | MAJO | Bug | Non-existent operators like "=+" should not be used |  |
| `S2761` | MAJO | Bug | Doubled prefix operators "!!" and "~~" should not be used |  |
| `S2995` | MAJO | Bug | "Object.ReferenceEquals" should not be used for value types |  |
| `S2997` | MAJO | Bug | "IDisposables" created in a "using" statement should not be returned |  |
| `S3005` | MAJO | Bug | "ThreadStatic" should not be used on non-static fields |  |
| `S3172` | MAJO | Bug | Delegates should not be subtracted |  |
| `S3244` | MAJO | Bug | Anonymous delegates should not be used to unsubscribe from Events |  |
| `S3249` | MAJO | Bug | Classes directly extending "object" should not call "base" in "GetHashCode" or "Equals" |  |
| `S3263` | MAJO | Bug | Static fields should appear in the order they must be initialized  |  |
| `S3343` | MAJO | Bug | Caller information parameters should come at the end of the parameter list |  |
| `S3346` | MAJO | Bug | Expressions used in "Debug.Assert" should not produce side effects |  |
| `S3453` | MAJO | Bug | Classes should not have only "private" constructors |  |
| `S3466` | MAJO | Bug | Optional parameters should be passed to "base" calls |  |
| `S3598` | MAJO | Bug | One-way "OperationContract" methods should have "void" return type |  |
| `S3603` | MAJO | Bug | Methods with "Pure" attribute should return a value  |  |
| `S3610` | MAJO | Bug | Nullable type comparison should not be redundant |  |
| `S3903` | MAJO | Bug | Types should be defined in named namespaces |  |
| `S3923` | MAJO | Bug | All branches in a conditional structure should not have exactly the same implementation |  |
| `S3926` | MAJO | Bug | Deserialization methods should be provided for "OptionalField" members |  |
| `S3927` | MAJO | Bug | Serialization event handlers should be implemented correctly |  |
| `S3981` | MAJO | Bug | Collection sizes and array length comparisons should make sense |  |
| `S4143` | MAJO | Bug | Collection elements should not be replaced unconditionally |  |
| `S4210` | MAJO | Bug | Windows Forms entry points should be marked with STAThread |  |
| `S4260` | MAJO | Bug | "ConstructorArgument" parameters should exist in constructors |  |
| `S4428` | MAJO | Bug | "PartCreationPolicyAttribute" should be used with "ExportAttribute" |  |
| `S6797` | MAJO | Bug | Blazor query parameter type should be supported |  |
| `S6798` | MAJO | Bug | [JSInvokable] attribute should only be used on public methods |  |
| `S6800` | MAJO | Bug | Component parameter type should match the route parameter type constraint |  |
| `S1206` | MINO | Bug | "Equals(Object)" and "GetHashCode()" should be overridden in pairs |  |
| `S2183` | MINO | Bug | Integral numbers should not be shifted by zero or more than their number of bits-1 |  |
| `S2184` | MINO | Bug | Results of integer division should not be assigned to floating point variables |  |
| `S2328` | MINO | Bug | "GetHashCode" should not reference mutable fields |  |
| `S2345` | MINO | Bug | Flags enumerations should explicitly initialize all their members |  |
| `S2674` | MINO | Bug | The length returned from a stream read should be checked |  |
| `S2934` | MINO | Bug | Property assignments should not be made for "readonly" fields not constrained to reference types |  |
| `S2955` | MINO | Bug | Generic parameters not constrained to reference types should not be compared to "null" |  |
| `S3363` | MINO | Bug | Date and time should not be used as a type for primary keys |  |
| `S3397` | MINO | Bug | "base.Equals" should not be used to check for reference equality in "Equals" if "base" is not "object" |  |
| `S3456` | MINO | Bug | "string.ToCharArray()" and "ReadOnlySpan<T>.ToArray()" should not be called redundantly |  |
| `S3887` | MINO | Bug | Mutable, non-private fields should not be "readonly" |  |

## Complejidad, tamaño y diseño de API

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S3060` | BLOC | Smell | "is" should not be used with "this" |  |
| `S6424` | BLOC | Smell | Interfaces for durable entities should satisfy the restrictions |  |
| `S2365` | CRIT | Smell | Properties should not make collection or array copies |  |
| `S3218` | CRIT | Smell | Inner class members should not shadow outer class "static" or type members |  |
| `S3776` | CRIT | Smell | Cognitive Complexity of methods should not be too high | `threshold` = `15`<br>`propertyThreshold` = `3` |
| `S107` | MAJO | Smell | Methods should not have too many parameters | `max` = `7` |
| `S1118` | MAJO | Smell | Utility classes should not have public constructors |  |
| `S1479` | MAJO | Smell | "switch" statements with many "case" clauses should have only one statement | `maximum` = `30` |
| `S1871` | MAJO | Smell | Two branches in a conditional structure should not have exactly the same implementation |  |
| `S2436` | MAJO | Smell | Types and methods should not have too many generic parameters | `max` = `2`<br>`maxMethod` = `3` |
| `S3246` | MAJO | Smell | Generic type parameters should be co/contravariant when possible |  |
| `S3597` | MAJO | Smell | "ServiceContract" and "OperationContract" attributes should be used together |  |
| `S3993` | MAJO | Smell | Custom attributes should be marked with "System.AttributeUsageAttribute" |  |
| `S6420` | MAJO | Smell | Client instances should not be recreated on each Azure Function invocation |  |
| `S907` | MAJO | Smell | "goto" statement should not be used |  |
| `S1192` | MINO | Smell | String literals should not be duplicated | `threshold` = `3` |
| `S3241` | MINO | Smell | Methods should not return values that are never used |  |
| `S3444` | MINO | Smell | Interfaces should not simply inherit from base interfaces with colliding members |  |
| `S3897` | MINO | Smell | Classes that provide "Equals(<T>)" should implement "IEquatable<T>" |  |

## Rendimiento

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S1215` | CRIT | Smell | "GC.Collect" should not be called |  |
| `S4635` | CRIT | Smell | Start index should be used instead of calling Substring |  |
| `S3063` | MAJO | Smell | "StringBuilder" data should be used |  |
| `S3169` | MAJO | Smell | Multiple "OrderBy" calls should not be used |  |
| `S1155` | MINO | Smell | "Any()" should be used to test for emptiness |  |
| `S1643` | MINO | Smell | Strings should not be concatenated using '+' in a loop |  |
| `S3247` | MINO | Smell | Duplicate casts should not be made |  |
| `S3260` | MINO | Smell | Non-derived "private" classes and records should be "sealed" |  |
| `S6607` | MINO | Smell | The collection should be filtered before sorting by using "Where" before "OrderBy" |  |
| `S6608` | MINO | Smell | Prefer indexing instead of "Enumerable" methods on types implementing "IList" |  |
| `S6609` | MINO | Smell | "Min/Max" properties of "Set" types should be used instead of the "Enumerable" extension methods |  |
| `S6610` | MINO | Smell | "StartsWith" and "EndsWith" overloads that take a "char" should be used instead of the ones that take a "string" |  |
| `S6612` | MINO | Smell | The lambda parameter should be used instead of capturing arguments in "ConcurrentDictionary" methods |  |
| `S6613` | MINO | Smell | "First" and "Last" properties of "LinkedList" should be used instead of the "First()" and "Last()" extension methods |  |
| `S6617` | MINO | Smell | "Contains" should be used instead of "Any" for simple equality checks |  |
| `S6618` | MINO | Smell | "string.Create" should be used instead of "FormattableString" |  |

## Código muerto y redundante

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S3427` | BLOC | Smell | Method overloads with default parameter values should not overlap |  |
| `S4487` | CRIT | Smell | Unread "private" fields should be removed |  |
| `S1066` | MAJO | Smell | Mergeable "if" statements should be combined |  |
| `S1144` | MAJO | Smell | Unused private types or members should be removed |  |
| `S1172` | MAJO | Smell | Unused method parameters should be removed |  |
| `S125` | MAJO | Smell | Sections of code should not be commented out |  |
| `S1854` | MAJO | Smell | Unused assignments should be removed |  |
| `S2326` | MAJO | Smell | Unused type parameters should be removed |  |
| `S2971` | MAJO | Smell | LINQ expressions should be simplified |  |
| `S3264` | MAJO | Smell | Events should be invoked |  |
| `S1116` | MINO | Smell | Empty statements should be removed |  |
| `S1125` | MINO | Smell | Boolean literals should not be redundant |  |
| `S1185` | MINO | Smell | Overriding members should do more than simply call the same member in the base class |  |
| `S1264` | MINO | Smell | A "while" loop should be used instead of a "for" loop |  |
| `S1481` | MINO | Smell | Unused local variables should be removed |  |
| `S1905` | MINO | Smell | Redundant casts should not be used |  |
| `S1939` | MINO | Smell | Inheritance list should not be redundant |  |
| `S2094` | MINO | Smell | Classes should not be empty |  |
| `S2219` | MINO | Smell | Runtime type checking should be simplified |  |
| `S2292` | MINO | Smell | Trivial properties should be auto-implemented |  |
| `S3261` | MINO | Smell | Namespaces should not be empty |  |
| `S3458` | MINO | Smell | Empty "case" clauses that fall through to the "default" should be omitted |  |
| `S3626` | MINO | Smell | Jump statements should not be redundant |  |
| `S3878` | MINO | Smell | Arrays should not be created for params parameters |  |
| `S4201` | MINO | Smell | Null checks should not be combined with "is" operator checks |  |

## Legibilidad, convenciones y estilo

| Clave | Sev. | Tipo | Qué exige | Parámetros del perfil |
|---|---|---|---|---|
| `S2178` | BLOC | Smell | Short-circuit logic should be used in boolean contexts |  |
| `S2306` | BLOC | Smell | "async" and "await" should not be used as identifiers |  |
| `S2368` | BLOC | Smell | Public methods should not have multidimensional array parameters |  |
| `S2437` | BLOC | Smell | Unnecessary bit operations should not be performed |  |
| `S2953` | BLOC | Smell | Methods named "Dispose" should implement "IDisposable.Dispose" |  |
| `S3237` | BLOC | Smell | "value" contextual keyword should be used |  |
| `S3443` | BLOC | Smell | Type should not be examined on "System.Type" instances |  |
| `S3875` | BLOC | Smell | "operator==" should not be overloaded on reference types |  |
| `S3877` | BLOC | Smell | Exceptions should not be thrown from unexpected methods |  |
| `S1006` | CRIT | Smell | Method overrides should not change parameter defaults |  |
| `S1186` | CRIT | Smell | Methods should not be empty |  |
| `S1699` | CRIT | Smell | Constructors should only call non-overridable methods |  |
| `S1944` | CRIT | Smell | Invalid casts should be avoided |  |
| `S1994` | CRIT | Smell | "for" loop increment clauses should modify the loops' counters |  |
| `S2198` | CRIT | Smell | Unnecessary mathematical comparisons should not be made |  |
| `S2223` | CRIT | Smell | Non-constant static fields should not be visible |  |
| `S2290` | CRIT | Smell | Field-like events should not be virtual |  |
| `S2346` | CRIT | Smell | Flags enumerations zero-value members should be named "None" |  |
| `S2479` | CRIT | Smell | Whitespace and control characters in string literals should be explicit |  |
| `S2692` | CRIT | Smell | "IndexOf" checks should not be for positive numbers |  |
| `S3217` | CRIT | Smell | "Explicit" conversions of "foreach" loops should not be used |  |
| `S3265` | CRIT | Smell | Non-flags enums should not be used in bitwise operations |  |
| `S3447` | CRIT | Smell | "[Optional]" should not be used on "ref" or "out" parameters |  |
| `S3451` | CRIT | Smell | "[DefaultValue]" should not be used when "[DefaultParameterValue]" is meant |  |
| `S3600` | CRIT | Smell | "params" should not be introduced on overrides |  |
| `S3904` | CRIT | Smell | Assemblies should have version information |  |
| `S3972` | CRIT | Smell | Conditionals should start on new lines |  |
| `S3973` | CRIT | Smell | A conditionally executed single line should be denoted by indentation |  |
| `S4015` | CRIT | Smell | Inherited member visibility should not be decreased |  |
| `S4019` | CRIT | Smell | Base class methods should not be hidden |  |
| `S4524` | CRIT | Smell | "default" clauses should be first or last |  |
| `S8367` | CRIT | Smell | Identifiers should not conflict with the C# 14 "field" contextual keyword |  |
| `S8368` | CRIT | Smell | Identifiers should not conflict with the C# 14 "extension" contextual keyword |  |
| `S8380` | CRIT | Smell | Return types named "partial" should be escaped with "@" |  |
| `S8381` | CRIT | Smell | "scoped" should be escaped when used as an identifier or type name in parenthesized lambda parameter lists |  |
| `S927` | CRIT | Smell | Parameter names should match base declaration and other partial definitions |  |
| `S108` | MAJO | Smell | Nested blocks of code should not be left empty |  |
| `S110` | MAJO | Smell | Inheritance tree of classes should not be too deep | `max` = `5` |
| `S1117` | MAJO | Smell | Local variables should not shadow class fields or properties |  |
| `S1121` | MAJO | Smell | Assignments should not be made from within sub-expressions |  |
| `S1123` | MAJO | Smell | "Obsolete" attributes should include explanations |  |
| `S1134` | MAJO | Smell | Track uses of "FIXME" tags |  |
| `S1168` | MAJO | Smell | Empty arrays and collections should be returned instead of null |  |
| `S127` | MAJO | Smell | "for" loop stop conditions should be invariant |  |
| `S2234` | MAJO | Smell | Arguments should be passed in the same order as the method parameters |  |
| `S2376` | MAJO | Smell | Write-only properties should not be used |  |
| `S2681` | MAJO | Smell | Multiline blocks should be enclosed in curly braces |  |
| `S2743` | MAJO | Smell | Static fields should not be used in generic types |  |
| `S2933` | MAJO | Smell | Fields that are only assigned in the constructor should be "readonly" |  |
| `S3010` | MAJO | Smell | Static fields should not be updated in constructors |  |
| `S3011` | MAJO | Smell | Reflection should not be used to increase accessibility of classes, methods, or fields |  |
| `S3262` | MAJO | Smell | "params" should be used on overrides |  |
| `S3358` | MAJO | Smell | Ternary operators should not be nested |  |
| `S3442` | MAJO | Smell | "abstract" classes should not have "public" constructors |  |
| `S3457` | MAJO | Smell | Composite format strings should be used correctly |  |
| `S3881` | MAJO | Smell | "IDisposable" should be implemented correctly |  |
| `S3885` | MAJO | Smell | "Assembly.Load" should be used |  |
| `S3925` | MAJO | Smell | "ISerializable" should be implemented correctly |  |
| `S3928` | MAJO | Smell | Parameter names used into ArgumentException constructors should match an existing one  |  |
| `S3971` | MAJO | Smell | "GC.SuppressFinalize" should not be called |  |
| `S4035` | MAJO | Smell | Classes implementing "IEquatable<T>" should be sealed |  |
| `S4050` | MAJO | Smell | Operators should be overloaded consistently |  |
| `S4070` | MAJO | Smell | Non-flags enums should not be marked with "FlagsAttribute" |  |
| `S4144` | MAJO | Smell | Methods should not have identical implementations |  |
| `S4200` | MAJO | Smell | Native methods should be wrapped |  |
| `S4220` | MAJO | Smell | Events should have proper arguments |  |
| `S4456` | MAJO | Smell | Parameter validation in yielding methods should be wrapped |  |
| `S4545` | MAJO | Smell | "DebuggerDisplayAttribute" strings should reference existing members |  |
| `S4581` | MAJO | Smell | "new Guid()" should not be used |  |
| `S6419` | MAJO | Smell | Azure Functions should be stateless |  |
| `S6561` | MAJO | Smell | Avoid using "DateTime.Now" for benchmarking or timing operations |  |
| `S6562` | MAJO | Smell | Always set the "DateTimeKind" when creating new "DateTime" instances |  |
| `S6575` | MAJO | Smell | Use "TimeZoneInfo.FindSystemTimeZoneById" without converting the timezones with "TimezoneConverter" |  |
| `S6580` | MAJO | Smell | Use a format provider when parsing date and time |  |
| `S101` | MINO | Smell | Types should be named in PascalCase |  |
| `S1075` | MINO | Smell | URIs should not be hardcoded |  |
| `S1104` | MINO | Smell | Fields should not have public accessibility |  |
| `S1110` | MINO | Smell | Redundant pairs of parentheses should be removed |  |
| `S1199` | MINO | Smell | Nested code blocks should not be used |  |
| `S1210` | MINO | Smell | "Equals" and the comparison operators should be overridden when implementing "IComparable" |  |
| `S1313` | MINO | Smell | IP addresses should not be hardcoded |  |
| `S1450` | MINO | Smell | Private fields only used as local variables in methods should become local variables |  |
| `S1694` | MINO | Smell | An abstract class should have both abstract and concrete methods |  |
| `S1940` | MINO | Smell | Boolean checks should not be inverted |  |
| `S2325` | MINO | Smell | Methods and properties that don't access instance data should be static |  |
| `S2342` | MINO | Smell | Enumeration types should comply with a naming convention | `format` = `^([A-Z]{1,3}[a-z0-9]+)*([A-Z]{2})?$`<br>`flagsAttributeFormat` = `^([A-Z]{1,3}[a-z0-9]+)*([A-Z]{2})?s$` |
| `S2344` | MINO | Smell | Enumeration type names should not have "Flags" or "Enum" suffixes |  |
| `S2386` | MINO | Smell | Mutable fields should not be "public static" |  |
| `S3220` | MINO | Smell | Method calls should not resolve ambiguously to overloads with "params" |  |
| `S3236` | MINO | Smell | Caller information arguments should not be provided explicitly |  |
| `S3251` | MINO | Smell | Implementations should be provided for "partial" methods |  |
| `S3267` | MINO | Smell | Loops should be simplified with "LINQ" expressions |  |
| `S3376` | MINO | Smell | Attribute, EventArgs, and Exception type names should end with the type being extended |  |
| `S3398` | MINO | Smell | "private" methods called only by inner classes should be moved to those classes |  |
| `S3400` | MINO | Smell | Methods should not return constants |  |
| `S3440` | MINO | Smell | Variables should not be checked against the values they're about to be assigned |  |
| `S3450` | MINO | Smell | Parameters with "[DefaultParameterValue]" attributes should also be marked "[Optional]" |  |
| `S3459` | MINO | Smell | Unassigned members should be removed |  |
| `S3604` | MINO | Smell | Member initializer values should not be redundant |  |
| `S3963` | MINO | Smell | "static" fields should be initialized inline |  |
| `S4052` | MINO | Smell | Types should not extend outdated base types |  |
| `S4061` | MINO | Smell | "params" should be used instead of "varargs" |  |
| `S4136` | MINO | Smell | Method overloads should be grouped together |  |
| `S4663` | MINO | Smell | Comments should not be empty |  |
| `S6588` | MINO | Smell | Use the "UnixEpoch" field instead of creating "DateTime" instances that point to the beginning of the Unix epoch |  |
| `S818` | MINO | Smell | Literal suffixes should be upper case |  |
| `S1133` | INFO | Smell | Deprecated code should be removed |  |
| `S1135` | INFO | Smell | Track uses of "TODO" tags |  |
