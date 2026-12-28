---
name: optiplant-async
description: "Use when: writing async methods, awaiting I/O, propagating CancellationToken, or reviewing code that mixes sync and async in Optiplant.Core. Covers: Task vs ValueTask, the .Result/.Wait deadlock trap, async void, CancellationToken propagation, ConfigureAwait, Task.Run misuse and exception unwrapping. Trigger keywords: async, await, Task, ValueTask, CancellationToken, .Result, .Wait, async void, deadlock, ConfigureAwait, Task.Run, GetAwaiter."
---

# Optiplant.Core — Async / Await Rules

`Optiplant.Core` runs inside ASP.NET Core request pipelines that are heavily I/O bound (SQL, Redis, S3, SMTP, WebSocket). Async mistakes in the framework surface as deadlocks, thread-pool starvation, and dropped cancellations across **every** consumer API. This skill codifies the async discipline enforced in the NuGet.

---

## 1. When to use / When NOT to use

**Apply this skill when:**
- Writing any method that does I/O (`SqlConnection`, `HttpClient`, `S3Client`, `IDatabase`, `SmtpClient`, file system).
- Reviewing an existing sync method that is about to call something async.
- Adding a new interface contract — deciding whether to expose `Task`, `ValueTask`, or sync.
- Seeing `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`, or `async void` in a diff.

**Do NOT apply when:**
- Writing pure CPU-bound helpers in `Helpers/` (static, no I/O) — those stay synchronous. See `optiplant-helpers`.
- The method is a trivial property getter or an in-memory transform.

---

## 2. Return type decision

| Method does… | Return type | Notes |
|---|---|---|
| I/O that is always async (`SELECT`, HTTP call, S3, SMTP) | `Task` / `Task<T>` | Default choice. |
| Hot path that is often synchronous (cache hit, in-memory lookup) | `ValueTask<T>` | Allocation-free on the sync path. Never await a `ValueTask` twice. |
| Fire-and-forget event handler | ❌ `async void` — **forbidden** in this framework (there are no events). |
| Pure CPU work, no await | plain sync `T` | Don't fake async by wrapping in `Task.FromResult` in a hot interface. |

### ValueTask caveats

```csharp
// ✅ cache-first read — usually sync
public ValueTask<User?> GetAsync(int id, CancellationToken ct = default)
{
    if (_cache.TryGet(id, out var user))
        return new ValueTask<User?>(user);
    return new ValueTask<User?>(LoadFromDbAsync(id, ct));
}

// ❌ awaiting the same ValueTask twice
var vt = service.GetAsync(id, ct);
var a = await vt;
var b = await vt; // InvalidOperationException
```

---

## 3. The `.Result` / `.Wait()` deadlock trap

ASP.NET Core does **not** have a `SynchronizationContext`, so `.Result` will not always deadlock — but it **will** in library code that a consumer may call from a context that does (legacy WinForms/WPF, xUnit sync test methods, MVC classic). The framework's rule is absolute:

### ❌ Never do this

```csharp
// ❌ blocks the calling thread, can deadlock consumers
var user = _service.GetUserAsync(id).Result;

// ❌ same class of bug
_service.SaveAsync(entity).Wait();

// ❌ "polite" version of the same bug
var token = _jwt.GenerateAsync(req).GetAwaiter().GetResult();
```

### ✅ Do this instead

```csharp
// Make the whole call chain async, top to bottom
public async Task<IActionResult> Get(int id, CancellationToken ct)
{
    var user = await _service.GetUserAsync(id, ct);
    return Ok(user);
}
```

**Exception — none.** Not even in `Program.cs` startup. If you need to block on a task in startup, the code shape is wrong; push the async call into `IHostedService.StartAsync` or an `async` `Main`.

---

## 4. `CancellationToken` propagation

Every framework method that does I/O must:
1. Accept `CancellationToken ct = default` as the **last** parameter.
2. Forward it to every downstream async call that accepts one (`ExecuteAsync(ct)`, `SendAsync(ct)`, `ReadAsync(ct)`).
3. Not swallow `OperationCanceledException` — let it bubble.

### ✅ Canonical repository

```csharp
public class UserRepository : IUserRepository
{
    private readonly IDatabaseContext _context;

    public UserRepository(IDatabaseContextFactory factory)
    {
        _context = factory.Create();
    }

    public Task<User?> GetAsync(int id, CancellationToken ct = default)
    {
        return _context.ExecuteAsync(async connection =>
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Id, Name FROM Users WHERE Id = @id";
            cmd.Parameters.Add(new SqlParameter("@id", id));
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            return await reader.ReadAsync(ct)
                ? new User { Id = reader.GetInt32(0), Name = reader.GetString(1) }
                : null;
        });
    }
}
```

### ❌ Anti-patterns

```csharp
// ❌ accepts token but never forwards it
public async Task<User?> GetAsync(int id, CancellationToken ct = default)
{
    await using var reader = await cmd.ExecuteReaderAsync(); // no ct!
    return await reader.ReadAsync(); // no ct!
}

// ❌ swallows cancellation at the service layer
try
{
    return await _repo.GetAsync(id, ct);
}
catch (OperationCanceledException)
{
    return null; // hides a real client disconnect from metrics
}

// ❌ converts cancellation into a generic error
catch (Exception)
{
    throw new AppException("GENERIC_ERROR", "Something failed");
}
```

Let `OperationCanceledException` propagate — `ExceptionHandlingMiddleware` already treats it as a benign client-disconnect.

### Cancellation checks in CPU loops

```csharp
foreach (var row in rows)
{
    ct.ThrowIfCancellationRequested();
    Process(row);
}
```

Call `ThrowIfCancellationRequested()` at safe points — never in the middle of a half-written transaction.

---

## 5. Naming and signature conventions

| Rule | Example |
|---|---|
| Async method names end in `Async` | `SendEmailAsync`, `UploadFileAsync`, `GetUserByIdAsync` |
| Exception: interface methods already released without `Async` suffix | keep the name; do **not** rename — it is a breaking change (see `optiplant-nuget-api`). |
| `CancellationToken` is the **last** parameter with default `= default` | `Task FooAsync(int id, CancellationToken ct = default)` |
| Never use `out` / `ref` with async | ❌ `async Task Foo(out int x)` won't compile — and tuple-returning is the workaround. |

---

## 6. `ConfigureAwait`, `Task.Run`, `async void`

### `ConfigureAwait(false)`
- ASP.NET Core has no `SynchronizationContext`, so `ConfigureAwait(false)` is a **no-op** in request handlers.
- The framework **does not enforce** `ConfigureAwait(false)` today. Don't add it by reflex; don't remove it if it's there.
- If you are writing a helper that might be called from a non-ASP.NET host (a `HostedService`, a CLI tool), adding `ConfigureAwait(false)` is fine and harmless.

### `Task.Run` — almost never
- `Task.Run(() => SomeAsync())` in ASP.NET Core moves I/O off one thread pool thread onto another — **pure waste**.
- Only acceptable use: wrapping a **CPU-bound** synchronous API that would otherwise block the request thread (e.g., large JSON parsing, image resize). Even then, prefer `ValueTask` + an `async` API if the underlying library offers one.

```csharp
// ❌ I/O already async, Task.Run adds nothing but overhead
return Task.Run(() => _db.ExecuteAsync(query));

// ✅ CPU-bound sync work offloaded so the request thread can return
return Task.Run(() => ExpensiveSyncParse(blob), ct);
```

### `async void`
Forbidden. There are no event handlers in `Optiplant.Core`. An `async void` method swallows the calling-thread context, cannot be awaited, and crashes the process on unhandled exceptions.

```csharp
// ❌ forbidden
public async void DoWorkInBackground() { await _something.RunAsync(); }

// ✅ use async Task and let the caller decide
public async Task DoWorkAsync(CancellationToken ct) { await _something.RunAsync(ct); }
```

---

## 7. Exceptions and awaited tasks

- `await` unwraps the first exception from the task — it does **not** give you an `AggregateException`.
- Catch the specific exception type you care about, not `AggregateException`.
- `AggregateException` only appears when you use `Task.WaitAll` / `.Result` / `.Wait()` — which are forbidden (see §3).
- Re-throw with bare `throw;` to preserve the stack (see `optiplant-security` R7).

```csharp
// ✅
try
{
    await _s3.UploadAsync(key, stream, ct);
}
catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
{
    throw new S3AccessDeniedException(key, ex);
}

// ❌ catches too much, loses stack
catch (AggregateException ex)
{
    throw ex.InnerException!;
}
```

---

## 8. Rules (A1–A8)

### A1 — I/O methods are async all the way
Any method that calls `ExecuteAsync`, `SendAsync`, `UploadAsync`, `ReadAsync`, `WriteAsync`, etc., is itself `async Task`/`Task<T>`. No sync wrappers.

### A2 — No `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`
Under any circumstance. Not in startup, not in tests, not as a "quick fix".

### A3 — `async void` is forbidden
The framework has no event handlers. Always `async Task`.

### A4 — `CancellationToken` is propagated
If a method accepts `CancellationToken ct`, it must forward it to every async callee that accepts one. Default value is `= default`, placed last.

### A5 — Don't swallow `OperationCanceledException`
Let it propagate. Client disconnects are not errors.

### A6 — `Task.Run` only for CPU offloading
Never for already-async I/O. Never as a "make it parallel" shortcut for awaiting multiple tasks — use `Task.WhenAll` instead.

### A7 — `await` once per task; don't re-await `ValueTask`
`ValueTask` is single-use. Convert to `Task` with `.AsTask()` if the value must be awaited more than once.

### A8 — Async naming
New async methods end in `Async`. Existing public methods without the suffix cannot be renamed (see `optiplant-nuget-api`).

---

## 9. Anti-patterns

```csharp
// ❌ A1/A2: sync-over-async
public User GetUser(int id) => _repo.GetAsync(id).Result;

// ❌ A2: startup blocking
var key = LoadKeyFromVaultAsync().GetAwaiter().GetResult();

// ❌ A3: async void
public async void OnLogin(int id) { await _audit.RecordAsync(id); }

// ❌ A4: token accepted but dropped
public Task SaveAsync(Order o, CancellationToken ct = default)
    => _db.ExecuteAsync(conn => conn.ExecuteAsync(sql)); // no ct

// ❌ A5: swallowing cancellation
catch (OperationCanceledException) { return; }

// ❌ A6: Task.Run around async
return Task.Run(async () => await _s3.UploadAsync(key, stream, ct));

// ❌ parallel with Task.Run instead of WhenAll
var t1 = Task.Run(() => _a.GetAsync(ct));
var t2 = Task.Run(() => _b.GetAsync(ct));
// ✅
var results = await Task.WhenAll(_a.GetAsync(ct), _b.GetAsync(ct));
```

---

## 10. Checklist before committing

- [ ] Method name ends in `Async` (unless it's an existing public contract that cannot change).
- [ ] Return type is `Task` / `Task<T>` / `ValueTask<T>` — never `async void`.
- [ ] No `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` anywhere in the change.
- [ ] `CancellationToken ct = default` is the last parameter and is forwarded to every async callee.
- [ ] `OperationCanceledException` is not swallowed or re-wrapped.
- [ ] No `Task.Run` wrapping already-async I/O.
- [ ] No `async void` (except — none allowed in this framework).
- [ ] Exception handling uses typed catches, not `AggregateException`.
- [ ] `throw;` (not `throw ex;`) in re-throw paths — see `optiplant-security` R7.

---

## 11. Related skills

- `optiplant-security` — R7 on exception preservation (`throw;` not `throw ex;`).
- `optiplant-logging` — L7 (log-once rule) interacts with re-throw patterns.
- `optiplant-context` — `IDatabaseContext.ExecuteAsync` is the canonical async entry point.
- `optiplant-exceptions` — how to wrap async exceptions without losing the original.
