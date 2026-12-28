---
name: optiplant-email
description: "Use when: enviando correos desde el backend .NET de Optiplant, investigando el flujo de notificación de excepciones por email, o configurando la cuenta SMTP de errores. Cubre IEmailError, EmailSender, el modelo EmailAccount, la integración automática con ExceptionHandlingMiddleware y las 2 tablas de BD (cuentasCorreos, correosExcepcion). Trigger keywords: email, correo, IEmailError, SMTP, excepción email, cuentasCorreos, notificación error, EmailSender."
---

# Optiplant.Core — Email (Notificación de excepciones)

Este skill cubre el motor de envío de correos del framework. En la práctica, el único uso legítimo en las APIs consumidoras es **dejar que el framework mande el correo de excepción automáticamente**. Casos manuales son la excepción — leer §4 antes de inyectar `IEmailError` vos mismo.

---

## 1. When to use / When NOT to use

**Use esta capa cuando:**
- Necesitás verificar por qué un correo de excepción no llegó (el flujo ya existe — hay que depurarlo, no reemplazarlo).
- Estás agregando un tipo de alerta **crítico de negocio** que no es una excepción (ej. un evento de integración que quedó sin procesar tras N reintentos).
- Un consumer del NuGet configura las opciones `Email:logoApp` y `Email:NameApp`.

**NO use esta capa cuando:**
- Querés mandar un correo transaccional (bienvenida, restablecer password, notificación al usuario final). Esto **no** es el propósito de `IEmailError`. Para correos de negocio, montar un servicio propio en el API consumidora — este framework solo cubre el canal de errores.
- Ya estás tirando una `Exception` desde un servicio. **El framework ya lo envía por vos** a través del `ExceptionHandlingMiddleware`.
- Querés cambiar el template del correo de error — el template vive en `EmailError.TemplateEmail(...)`, eso es una modificación al framework y requiere PR.

---

## 2. Public API surface

### 2.1 `IEmailError` — `Services/Email/Interfaces/IEmailError.cs`

```csharp
public interface IEmailError
{
    // Único punto de entrada público. Toma la excepción y un JSON con metadata
    // de la request (OriginDomain, Body, Parameters, Path, CorrelationId).
    // Devuelve true si el correo se envió, false si hubo error interno.
    bool SendEmail(Exception ex, string Params);
}
```

Implementación: `EmailError` — `Services/Email/Engines/EmailError.cs`. Hereda de `EmailSender`.

### 2.2 `IEmailSender` — `Services/Email/Interfaces/IEmailSender.cs`

```csharp
public interface IEmailSender
{
    void CredentialSettings(string email, string password);
    void Send(MailMessage message);
}
```

**No inyectar `IEmailSender` directamente** desde una API consumidora — es el padre técnico de `EmailError` y no sabe de dónde sacar la cuenta SMTP. Siempre usar `IEmailError`.

### 2.3 `RequestMetadataError` — `Services/Email/Models/RequestMetadataError.cs`

```csharp
public class RequestMetadataError
{
    public string? OriginDomain  { get; set; }
    public string? Body          { get; set; }
    public string? Parameters    { get; set; }
    public string? Path          { get; set; }
    public string? CorrelationId { get; set; }
}
```

DTO que el `ExceptionHandlingMiddleware` serializa como el parámetro `Params` de `SendEmail`.

### 2.4 `EmailAccount` — `Services/Email/Models/EmailAccount.cs`

POCO interno con los 5 campos que devuelve la query de `dbo.cuentasCorreos`: `Mail`, `Password`, `SenderName`, `Subject`, `Recipient`. No es API pública — no construirlo desde fuera.

---

## 3. Registration & DI

Ya registrado en `OptiplantCoreExtensions.AddOptiplantCore()`:

```csharp
services.TryAddScoped<IEmailSender, EmailSender>();
services.TryAddScoped<IEmailError, EmailError>();
```

Ciclo de vida: **Scoped** — depende de `IDatabaseContextFactory`, `IConfiguration`, `ILogger<T>`, `ICorrelationIdAccessor`.

`EmailError` se construye cargando la cuenta SMTP en su constructor (una llamada a BD por request). Si la carga falla, **no tira**: loguea el error y deja `emailAccount = null`, para que un fallo en la cuenta de correos no tumbe la request.

---

## 4. Usage patterns

### 4.1 Flujo automático (el 99% de los casos)

```csharp
// ✅ CORRECTO — no hacer nada. Dejar que explote.
public async Task<Pedido> ObtenerPedido(int id)
{
    var pedido = await _repo.GetAsync(id);
    if (pedido is null)
        throw new PedidoNoEncontradoException(id); // hereda de AppException

    return pedido;
}
```

Qué pasa por dentro:
1. La excepción sube hasta `ExceptionHandlingMiddleware.InvokeAsync`.
2. El middleware arma un `RequestMetadataError` con body + querystring + path + correlationId.
3. Resuelve `IEmailError` vía `context.RequestServices.GetService<IEmailError>()`.
4. Llama `emailError?.SendEmail(ex, JsonSerializer.Serialize(metadata))` en fire-and-forget (`_ = ...`).
5. Si el status es `601` (SessionException) **no** se envía correo — no es un bug.

### 4.2 Alerta manual de negocio (caso excepcional)

Usar solo cuando un evento de negocio **crítico** merece una alerta pero no es una excepción. Ejemplo: job que falló tras N reintentos y no levantó exception porque fue catch-and-log.

```csharp
// ✅ ACEPTABLE — evento crítico no-exception
public class ReconciliacionJob(
    IEmailError emailError,
    ILogger<ReconciliacionJob> logger)
{
    public async Task EjecutarAsync()
    {
        var fallidos = await _repo.GetFallidosAsync();
        if (fallidos.Count > _umbral)
        {
            var fake = new InvalidOperationException(
                $"Reconciliación superó umbral: {fallidos.Count} fallidos.");

            var metadata = new RequestMetadataError
            {
                Path          = "job/reconciliacion",
                OriginDomain  = Environment.MachineName,
                CorrelationId = Guid.NewGuid().ToString()
            };

            emailError.SendEmail(fake, JsonSerializer.Serialize(metadata));
            logger.LogWarning("Alerta manual disparada: {Count}", fallidos.Count);
        }
    }
}
```

**Regla:** este patrón debe quedar documentado en el ticket que justifica el correo manual. Si dudás, **tirá la excepción** y dejá que el middleware haga el trabajo.

### 4.3 Obtener la cuenta SMTP

No hay que hacer nada. La carga ocurre en el constructor de `EmailError` via `GetEmailAccount()`:

```sql
SELECT
    mail,
    password,
    nombreRemitente,
    asunto,
    (SELECT STRING_AGG(correo, ',') FROM dbo.correosExcepcion) AS recipient
FROM dbo.cuentasCorreos
WHERE nombre = 'EXCEPCION'
```

- `dbo.cuentasCorreos` → una fila con `nombre = 'EXCEPCION'` que tiene la cuenta remitente.
- `dbo.correosExcepcion` → una fila por cada destinatario en copia oculta (`Bcc`).

Ambas tablas viven en la BD `Default`. Si faltan, el constructor loguea el error pero **no tira** — el próximo `SendEmail` fallará silenciosamente devolviendo `false`.

---

## 5. Configuration

### 5.1 `appsettings.json`

```json
{
  "Email": {
    "logoApp": "optiplant",   // nombre del PNG en opc.optiplan.co/imagenes/<x>.png
    "NameApp": "Mi API"        // aparece en el subject y header del template
  }
}
```

Estas dos claves son las **únicas** que el framework lee vía `IConfiguration`.

### 5.2 Credenciales SMTP

- **No** se configuran en `appsettings.json`.
- Viven en la BD (`dbo.cuentasCorreos`).
- Razón: multi-app y multi-cuenta. Distintas APIs consumen el mismo framework pero cada una puede rotar la cuenta sin redeploy.

### 5.3 Host SMTP

Hardcodeado en `EmailSender`:

```csharp
smtp = new SmtpClient
{
    Host            = "smtp.gmail.com",
    Port            = 587,
    EnableSsl       = true,
    DeliveryMethod  = SmtpDeliveryMethod.Network,
    UseDefaultCredentials = false
};
```

Si hace falta cambiar esto → modificación al framework, PR contra `01_DESARROLLO`, evaluar breaking change.

---

## 6. Rules

1. **R1 — El middleware ya manda los correos.** Las APIs consumidoras **NO** deben llamar `IEmailError.SendEmail` dentro de un `catch` para reportar la excepción — el middleware lo hace. Si lo hacés vos, el correo sale duplicado.
2. **R2 — Inyectar `IEmailError` es legal solo para alertas manuales de negocio** (§4.2). Documentarlo en el PR y en el ticket.
3. **R3 — Nunca instanciar `SmtpClient` directamente** desde un consumidor del NuGet. Ya existe uno configurado; reusarlo vía `IEmailError`.
4. **R4 — Nunca hardcodear `smtp.gmail.com`, credenciales o destinatarios** en código de aplicación. Todo viene de BD (credenciales) o `appsettings` (branding).
5. **R5 — Nunca loguear la contraseña SMTP.** El `ILogger<EmailError>` solo puede loguear `emailAccount?.Mail` (el remitente), nunca `emailAccount.Password` (regla 8 CLAUDE.md).
6. **R6 — El template del correo vive en `TemplateEmail(...)`.** No construir HTML a mano concatenando el stack en otro lugar del framework.
7. **R7 — `SessionException` NO dispara correo.** El middleware lo filtra con status `601`. Esto es intencional: errores de auth del usuario no son fallos del sistema.
8. **R8 — Las queries a `cuentasCorreos`/`correosExcepcion` deben estar parametrizadas.** La query actual es literal (sin parámetros) porque no toma input del usuario. Si la extendés, parametrizá (R1 de `optiplant-security`).

---

## 7. Anti-patterns

```csharp
// ❌ Llamar IEmailError dentro de un catch de un servicio — duplica el envío
public async Task<Pedido> GetAsync(int id)
{
    try { return await _repo.GetAsync(id); }
    catch (Exception ex)
    {
        _email.SendEmail(ex, "{}"); // el middleware ya lo va a mandar
        throw;
    }
}

// ❌ Armar tu propio SmtpClient
var smtp = new SmtpClient("smtp.gmail.com", 587)
{
    Credentials = new NetworkCredential("admin@optiplant.co", "hunter2"),
    EnableSsl   = true
};
smtp.Send("me@optiplant.co", "admin@x.co", "error", ex.ToString());

// ❌ Hardcodear destinatarios en código
message.Bcc.Add("juan@optiplant.co");
message.Bcc.Add("andres@optiplant.co");

// ❌ Loguear la password SMTP
_logger.LogDebug("SMTP creds = {Mail}:{Pass}", emailAccount.Mail, emailAccount.Password);

// ❌ Concatenar el stack trace a mano en el body
var body = "Error: " + ex.Message + "<br>" + ex.StackTrace; // usá TemplateEmail()

// ❌ Inyectar IEmailSender en lugar de IEmailError — pierde la cuenta SMTP
public MyService(IEmailSender sender) { /* ... */ } // NO, usá IEmailError
```

---

## 8. Checklist al tocar Email

- [ ] ¿Estás seguro de que tu caso no se cubre con lanzar una `AppException` y dejar que el middleware actúe?
- [ ] Si es alerta manual, el ticket/PR justifica **por qué** no puede ser una excepción.
- [ ] No estás instanciando `SmtpClient` ni `EmailSender` a mano.
- [ ] No estás logueando la password SMTP.
- [ ] No agregaste credenciales ni destinatarios hardcodeados.
- [ ] Si tocaste `cuentasCorreos`/`correosExcepcion`, las queries siguen parametrizadas y el test de integración corre.
- [ ] Si cambiaste el template, validaste el render en un cliente real (Outlook/Gmail).

---

## 9. Related skills

- **optiplant-exceptions** — `AppException` es el trigger natural del flujo de correo. `SessionException` específicamente se excluye.
- **optiplant-context** — `EmailError` consume `IDatabaseContextFactory.Create()` para leer la cuenta SMTP.
- **optiplant-security** — reglas de parametrización (R1) y de no loguear secretos (R4) aplican acá también.
- **optiplant-response** — cuando el middleware atrapa la excepción, además de mandar el correo, devuelve al cliente un `Results<string>.Error(...)` serializado (mismo envelope que `IResponseBuilder`).
