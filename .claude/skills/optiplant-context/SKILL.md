---
name: optiplant-context
description: Use this skill whenever code needs to read from or write to a database in the Optiplant backend. Covers IDatabaseContext, IDatabaseContextFactory, provider resolution (SqlServer/PostgreSql), DI registration, correlation id, and transactions. Trigger on mentions of "database", "context", "DbConnection", "SqlConnection", "repository", "IDatabaseContext", "factory.Create", or when adding a new Service/Repository that runs SQL.
---

# Optiplant.Core — Context (Database Access)

The `Optiplant.Core.Context` namespace is the **only** approved way to open database connections in the Optiplant backend. Do not `new SqlConnection()` directly in services — always go through the factory.

## 1. Public API

**Interface** — [optiplant-core/Context/Interfaces/IDatabaseContext.cs](optiplant-core/Context/Interfaces/IDatabaseContext.cs)

```csharp
public interface IDatabaseContext
{
    void       Execute(Action<DbConnection> action);
    T          Execute<T>(Func<DbConnection, T> func);
    Task       ExecuteAsync(Func<DbConnection, Task> func);
    Task<T>    ExecuteAsync<T>(Func<DbConnection, Task<T>> func);
}
```

**Factory** — [optiplant-core/Context/Factories/IDatabaseContextFactory.cs](optiplant-core/Context/Factories/IDatabaseContextFactory.cs)

```csharp
IDatabaseContext Create(string connectionName = "Default");
```

**Engines** — `SqlServerContext`, `PostgreSqlContext` (both inherit `DatabaseContextBase`). You never instantiate these directly; the factory picks one based on config.

**Provider enum** — [optiplant-core/Context/Providers/DatabaseProvider.cs](optiplant-core/Context/Providers/DatabaseProvider.cs): `SqlServer | PostgreSql`.

## 2. DI Registration

Already wired in `AddOptiplantCore()`:

```csharp
services.AddSingleton<IDatabaseContextFactory, DatabaseContextFactory>();
services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
```

In `Program.cs`:

```csharp
builder.Services.AddOptiplantCore();
```

**Scoping rules:**
- `IDatabaseContextFactory` → **Singleton** (inject it anywhere)
- `IDatabaseContext` → create per service instance via `factory.Create()`, store in a `readonly` field
- `ICorrelationIdAccessor` → **Scoped** (per HTTP request)

## 3. Configuration

`appsettings.json`:

```json
{
  "Database": {
    "Provider": "SqlServer",
    "Default": "Server=...;Database=...;...",
    "Auditory": "Server=...;Database=Audit;..."
  }
}
```

- `Database:Provider` → resolved by `DatabaseProviderResolver` → picks `SqlServerContext` or `PostgreSqlContext`.
- `Database:<name>` → connection string looked up by the name passed to `Create(name)`.

## 4. Canonical Usage (copy this shape)

```csharp
public class SidebarService(IDatabaseContextFactory contextFactory) : ISidebar
{
    private readonly IDatabaseContext _context = contextFactory.Create();

    public List<AcordeonDto> BringMenuSidebar(int idApp, int idRol, int idUsuario)
    {
        return _context.Execute(connection =>
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT ... FROM menu WHERE id_app = @idApp";
            // add params, execute, map, return
            return result;
        });
    }
}
```

**Async version** — prefer this for new code:

```csharp
return await _context.ExecuteAsync(async connection =>
{
    await using var cmd = connection.CreateCommand();
    // ...
    return await cmd.ExecuteScalarAsync();
});
```

## 5. Secondary Connection

When you need a non-default database (audit, reporting, etc.):

```csharp
private readonly IDatabaseContext _audit = contextFactory.Create("Auditory");
```

The name must match a key under `Database:` in config.

## 6. Transactions

The base `Execute` opens + disposes the connection for you, but **transactions are manual**. Pattern from `DbLoginAuditoryHandlerExtensions.cs`:

```csharp
_context.Execute(connection =>
{
    using var tx = connection.BeginTransaction();
    try
    {
        // cmd1.Transaction = tx; cmd1.ExecuteNonQuery();
        // cmd2.Transaction = tx; cmd2.ExecuteNonQuery();
        tx.Commit();
    }
    catch
    {
        tx.Rollback();
        throw;
    }
});
```

## 7. Correlation Id

For logging/tracing tied to the current HTTP request, inject `ICorrelationIdAccessor` alongside the factory:

```csharp
public class TraceabilityTracker(
    IDatabaseContextFactory contextFactory,
    ICorrelationIdAccessor correlation)
{
    private readonly IDatabaseContext _context = contextFactory.Create();

    public void Track(string action)
    {
        var cid = correlation.CorrelationId; // from HttpContext.Items["X-Correlation-ID"]
        _context.Execute(conn => { /* INSERT ... VALUES (@cid, @action) */ });
    }
}
```

## 8. Gotchas / Rules

- ❌ **Never** `new SqlConnection(...)` in a service. Always go through the factory.
- ❌ **Never** cast `connection as SqlConnection` without a null check if you want the code to stay provider-agnostic. If the query is SqlServer-specific (e.g. `SqlDataAdapter`), document it.
- ❌ **Never** hold an `IDatabaseContext` as a static/singleton field — the factory is the singleton, the context is cheap to create.
- ✅ Connection disposal is automatic inside `Execute`/`ExecuteAsync` — don't wrap `connection` in another `using`.
- ✅ Prefer `ExecuteAsync` for any new code path that is awaited.
- ✅ One `Create()` call per service instance, stored in a `readonly` field — mirrors the pattern in `SidebarService`, `TraceabilityTracker`, and the audit handler.

## 9. Checklist When Adding a New Repository/Service

1. Constructor takes `IDatabaseContextFactory` (and `ICorrelationIdAccessor` if auditing).
2. Store `_context = factory.Create("<name>")` as `readonly`.
3. Write all SQL inside `_context.Execute(...)` / `ExecuteAsync(...)` lambdas.
4. Register the service in DI with `AddScoped`.
5. If introducing a new connection string, add it under `Database:<name>` in every environment's `appsettings.*.json`.
