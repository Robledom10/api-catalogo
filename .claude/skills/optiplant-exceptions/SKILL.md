---
name: optiplant-exceptions
description: "Use when: lanzando, capturando o creando excepciones de dominio en el backend .NET de Optiplant. Cubre la jerarquía AppException, BusinessRuleException (base de los errores de negocio, también en las tools MCP), las excepciones de Auth (JwtConfigurationException, MissingJwtSecretException, SessionException), RequestLimitException, y las reglas de manejo de errores del framework. Trigger en menciones de 'exception', 'AppException', 'throw', 'ErrorCode', 'JWT error', 'session error', 'request limit', o cuando se agrega una nueva excepción de dominio."
---
# Optiplant Core — Exceptions Guide

Este skill define cómo usar y extender la jerarquía de excepciones del framework `Optiplant.Core`. Toda excepción de dominio en cualquier API consumidora **debe** apoyarse en esta jerarquía.

---

## 1. Namespaces

```csharp
using Optiplant.Core.Exceptions.Base;   // AppException, BusinessRuleException, RequestLimitException
using Optiplant.Core.Exceptions.Auth;   // JwtConfigurationException, MissingJwtSecretException, SessionException
```

> Nota: `RequestLimitException` está físicamente en `Exceptions/Base/` pero su namespace es `Optiplant.Core.Exceptions.Auth`.

---

## 2. Jerarquía

```
System.Exception
└── AppException (abstract)            → Exceptions/Base/AppException.cs
    ├── BusinessRuleException (abstract) → Exceptions/Base/BusinessRuleException.cs
    ├── RequestLimitException          → Exceptions/Base/RequestLimitException.cs
    ├── JwtConfigurationException      → Exceptions/Auth/JwtConfigurationException.cs
    ├── MissingJwtSecretException      → Exceptions/Auth/MissingJwtSecretException.cs
    └── SessionException               → Exceptions/Auth/SessionException.cs
```

---

## 3. `AppException` — Clase base

```csharp
public abstract class AppException : Exception
{
    public string? ErrorCode { get; }

    protected AppException(string message, string? errorCode = null);
    protected AppException(string message, string? errorCode, Exception innerException);
}
```

### Reglas

- Es **abstracta** — nunca instanciarla directamente.
- Toda excepción de dominio del ecosistema Optiplant **debe** heredar de `AppException` (regla 5.5 de CLAUDE.md).
- `ErrorCode` es un string opcional en `SCREAMING_SNAKE_CASE` que identifica unívocamente la causa (lo consume el `ExceptionHandlingMiddleware` y el `IResponseBuilder` para construir la respuesta estándar).
- Si la excepción envuelve otra causa raíz, usar **siempre** el constructor con `innerException` para preservar la cadena de errores. No hacer `throw new X(ex.Message)` — perdés el stack y el inner.

---

## 4. Excepciones existentes

| Excepción                            | ErrorCode                                 | Mensaje por defecto                                           | Uso                                                                                                                                                                                                                                                                                                                                                                           |
| ------------------------------------- | ----------------------------------------- | ------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `RequestLimitException`             | `REQUEST_LIMIT_CONFIGURATION_EXCEPTION` | "El manejo del límite de peticiones no fue configurada."     | Falla al resolver/configurar el atributo `[CustomRequestLimit]` o el filtro de rate limiting.                                                                                                                                                                                                                                                                               |
| `JwtConfigurationException`         | `JWT_CONFIGURATION_ERROR`               | "La configuración JWT no se pudo cargar."                    | La sección de configuración JWT no existe o está mal formada.                                                                                                                                                                                                                                                                                                              |
| `MissingJwtSecretException`         | `JWT_SECRET_MISSING`                    | "La variable de entorno JWT_SECRET_KEY no está configurada." | Falta la env var `JWT_SECRET_KEY` al construir el `JwtService`.                                                                                                                                                                                                                                                                                                           |
| `SessionException`                  | *(ninguno)*                             | `""`                                                        | Errores de sesión de usuario (token inválido, expirado, sesión revocada). El mensaje siempre debe pasarse explícito.                                                                                                                                                                                                                                                      |
| `BusinessRuleException` (abstracta) | El de la subclase (obligatorio)           | El de la subclase                                             | Base de toda violación de una regla de negocio de un backend (`PAGINA_CON_HIJAS`…): constructor `(string message, string errorCode)`. Su mensaje es para la persona o el agente tal cual. Una tool MCP que la lanza devuelve un error de la tool con ese código (skill `optiplant-mcp-tools`). Las fallas del framework (datos, S3, mapeo) no son reglas de negocio. |

---

## 5. Cómo lanzarlas

### 5.1 Caso simple

```csharp
if (string.IsNullOrEmpty(secret))
    throw new MissingJwtSecretException();
```

### 5.2 Con mensaje custom

```csharp
throw new SessionException("La sesión del usuario expiró.");
```

### 5.3 Envolviendo una causa raíz (preferido cuando hay `catch`)

`AppException` expone el constructor con `innerException` solo desde subclases. Si necesitás envolver otra excepción, agregá el constructor adecuado en la subclase:

```csharp
public class JwtConfigurationException : AppException
{
    public JwtConfigurationException(string message = "La configuración JWT no se pudo cargar.")
        : base(message, "JWT_CONFIGURATION_ERROR") { }

    public JwtConfigurationException(string message, Exception innerException)
        : base(message, "JWT_CONFIGURATION_ERROR", innerException) { }
}
```

Y usarlo así:

```csharp
try
{
    _jwtConfig = configuration.GetSection("Jwt").Get<JwtOptions>()
        ?? throw new InvalidOperationException("Section Jwt missing");
}
catch (Exception ex)
{
    throw new JwtConfigurationException("No se pudo cargar la configuración JWT.", ex);
}
```

> Importante: el equipo decidió que **es mejor mandar el `innerException`** cuando se envuelve otra excepción — preserva la causa raíz para diagnóstico. No descartarlo.

---

## 6. Cómo capturarlas

### 6.1 Regla general

- **No** capturar `Exception` genérica salvo en `ExceptionHandlingMiddleware`.
- **No** usar `throw ex;` — siempre `throw;` para preservar el stack trace (regla 5.5 de CLAUDE.md).

```csharp
// CORRECTO
catch (SessionException)
{
    throw;
}

// INCORRECTO
catch (SessionException ex)
{
    throw ex; // destruye el stack
}
```

### 6.2 Captura granular

Cuando un servicio puede tirar varias `AppException` distintas, atrapar la más específica primero:

```csharp
try
{
    await _jwtService.ValidateAsync(token);
}
catch (MissingJwtSecretException)
{
    // bootstrap problem — no se debe seguir
    throw;
}
catch (JwtConfigurationException)
{
    throw;
}
catch (SessionException ex)
{
    _logger.LogWarning("Sesión inválida: {Message}", ex.Message);
    throw;
}
```

### 6.3 Captura por categoría

Para tratar todas las excepciones de dominio uniformemente (típicamente solo en middleware):

```csharp
catch (AppException ex)
{
    _logger.LogWarning(ex, "Domain exception {ErrorCode}", ex.ErrorCode);
    return _responseBuilder.Error(ex.ErrorCode, ex.Message);
}
```

---

## 7. Cómo agregar una nueva excepción

1. Decidir la **categoría** → carpeta `Exceptions/Auth/`, `Exceptions/Base/`, o crear una nueva subcarpeta justificada por dominio (ej. `Exceptions/Database/`).
2. El namespace debe seguir `Optiplant.Core.Exceptions.<Category>`.
3. Heredar de `AppException`. Nunca de `Exception` directamente.
4. Definir un `ErrorCode` único en `SCREAMING_SNAKE_CASE`.
5. Proveer un mensaje por defecto en español (consistente con las existentes).
6. Si la excepción puede envolver otra, agregar el segundo constructor con `innerException`.
7. Un tipo público por archivo, nombre del archivo = nombre del tipo (regla 5.1 de CLAUDE.md).

### Plantilla

```csharp
using Optiplant.Core.Exceptions.Base;

namespace Optiplant.Core.Exceptions.Auth
{
    public class TokenExpiredException : AppException
    {
        public TokenExpiredException(string message = "El token de acceso expiró.")
            : base(message, "TOKEN_EXPIRED")
        {
        }

        public TokenExpiredException(string message, Exception innerException)
            : base(message, "TOKEN_EXPIRED", innerException)
        {
        }
    }
}
```

### Checklist al agregar

- [ ] Hereda de `AppException`.
- [ ] `ErrorCode` único y en `SCREAMING_SNAKE_CASE`.
- [ ] Mensaje por defecto claro y en español.
- [ ] Constructor con `innerException` si aplica.
- [ ] Archivo en la carpeta correcta de `Exceptions/`.
- [ ] Un tipo público por archivo.
- [ ] La nueva excepción es **API pública** del NuGet — agregarla cuenta como cambio de superficie. Eliminarla o renombrarla es **breaking change** y requiere `[Obsolete]` (regla 6.1 de CLAUDE.md).

---

## 8. Anti-patrones (NO hacer)

```csharp
// ❌ No instanciar AppException directamente — es abstract
throw new AppException("algo falló");

// ❌ No usar Exception genérica para errores de dominio
throw new Exception("Token inválido");

// ❌ No tirar System.* exceptions para reglas de negocio
throw new InvalidOperationException("La sesión expiró");

// ❌ No perder el inner exception
catch (Exception ex)
{
    throw new SessionException("Falló la validación"); // perdemos ex
}

// ❌ No reescribir el stack
catch (SessionException ex) { throw ex; }

// ❌ No loguear datos sensibles en el mensaje (regla 8 de CLAUDE.md)
throw new JwtConfigurationException($"Falló con secret={secret}");
```

---

## 9. Interacción con el middleware y la respuesta estándar

- `ExceptionHandlingMiddleware` (en `Middlewares/`) es el **único lugar** donde se atrapa `Exception` genérica.
- Para excepciones que heredan de `AppException`, el middleware usa `ErrorCode` + `Message` para construir la respuesta vía `IResponseBuilder` (regla 9 de CLAUDE.md).
- Por eso es crítico que cada subclase defina un `ErrorCode` estable: los consumidores del API se basan en él para discriminar errores en el frontend.
