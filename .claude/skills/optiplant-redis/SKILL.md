---
name: optiplant-redis
description: "Use when: caching, reading from Redis, invalidating cache entries, or wiring a new Redis-backed feature in the Optiplant .NET backend. Covers: IRedisCacheStore (typed high-level API), IRedisDB (low-level IDatabase escape hatch), KeyGenerator, RedisSerializer, NoParams marker and AddRedisServices() DI registration. Trigger keywords: Redis, cache, IRedisCacheStore, IRedisDB, KeyGenerator, StackExchange.Redis, cache invalidation, NoParams, RedisDB, cache TTL."
---

# Optiplant.Core — Redis

The `Optiplant.Core.Services.Redis` namespace is the **only** approved way to talk to Redis from the Optiplant backend. Never new up a `ConnectionMultiplexer`, never hand-craft cache keys with string concat, and never reach for `IDatabase` directly from a service — always go through `IRedisCacheStore` (preferred) or `IRedisDB` (escape hatch).

## 1. When to use / When NOT to use

**Use `IRedisCacheStore`** (default choice) for:
- Caching the result of an expensive query keyed by some input parameters.
- Storing typed lists / string values with automatic SHA256 key derivation and JSON serialization.
- Invalidating cache entries by prefix + params (via `Delete`).

**Use `IRedisDB`** only when:
- You need a Redis command not exposed by `IRedisCacheStore` (e.g. `SortedSet`, `Hash`, `PubSub`, Lua scripts, `KEYS` scan, TTL inspection).
- You are implementing new high-level helpers on top of the raw `IDatabase`.

**Do NOT use Redis** for:
- Session/authorization state that must survive a single instance restart cleanly — use the database.
- Domain data that must be strongly consistent (Redis is a cache, not a source of truth).
- Payloads larger than a few hundred KB — set a TTL and consider S3 instead.

## 2. Public API surface

**High-level — `IRedisCacheStore`** (`Services/Redis/Interfaces/IRedisCacheStore.cs`):

```csharp
public interface IRedisCacheStore
{
    TValue? ExecuteRedis<TParams, TValue>(string prefix, TParams parameters,
        Func<IDatabase, string, TValue> func, string? literalKey = null);

    bool SetString<TParams, TValue>(string prefix, TParams parameters, TValue values,
        TimeSpan? expiry = null, string? literalKey = null);
    TValue? GetString<TParams, TValue>(string prefix, TParams parameters, string? literalKey = null);

    bool SetList<TParams, TValue>(string prefix, TParams parameters, IEnumerable<TValue> values,
        TimeSpan? expiry = null, string? literalKey = null);
    List<TValue>? GetList<TParams, TValue>(string prefix, TParams parameters, string? literalKey = null);

    bool Append<TParams, TValue>(string prefix, TParams parameters, TValue value,
        TimeSpan? expiry = null, string? literalKey = null);
    bool AppendRange<TParams, TValue>(string prefix, TParams parameters, IEnumerable<TValue> values,
        TimeSpan? expiry = null, string? literalKey = null);

    bool Delete<TParams>(string prefix, TParams parameters, string? literalKey = null);
    bool Exist<TParams>(string prefix, TParams parameters, string? literalKey = null);
}
```

**Low-level — `IRedisDB`** (`Services/Redis/Interfaces/IRedisDB.cs`):

```csharp
public interface IRedisDB
{
    void      Execute(Action<IDatabase> action);
    T         Execute<T>(Func<IDatabase, T> func);
    Task      ExecuteAsync(Func<IDatabase, Task> action);
    Task<T>   ExecuteAsync<T>(Func<IDatabase, Task<T>> func);
}
```

**Helpers** (`Services/Redis/Helpers/`):
- `KeyGenerator.ToHash256(prefix, parameters)` — builds `"{prefix}:{sha256}"` from a normalized JSON of `parameters`. Always reached through `IRedisCacheStore` — do **not** call it by hand.
- `RedisSerializer` — `ForString<T>`, `FromString<T>`, `ForList<T>`, `FromList<T>`, plus `ForHash`, `ForSet`, `ForSortedSet*` when you drop to `IRedisDB`.

**Marker type** — `Optiplant.Core.Services.Redis.Models.NoParams` (singleton `NoParams.Instance`). Use it when the cache entry is **global** and has no input — e.g. a feature-flag payload or a warmed lookup table.

## 3. Registration & DI

`AddRedisServices()` is **separate** from `AddOptiplantCore()` because Redis is optional. Consumers opt in:

```csharp
// Program.cs
builder.Services.AddOptiplantCore();
builder.Services.AddRedisServices();   // opt-in — only if the API needs Redis
```

From `Services/Redis/Extensions/RedisExtensions.cs`:

```csharp
services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(sp.GetRequiredService<IConfiguration>()["Redis:Connection"]!));
services.AddSingleton<IRedisDB, RedisDB>();
services.AddSingleton<IRedisCacheStore, RedisCacheStore>();
```

**All three registrations are `Singleton`** — `IConnectionMultiplexer` is thread-safe and must be shared across the process. Do not register any Redis service as `Scoped` or `Transient`.

## 4. Usage patterns

### 4.1 Cache an expensive query (canonical pattern)

```csharp
public sealed class UserDirectoryService(IRedisCacheStore cache, IUserRepository repo)
{
    private const string CachePrefix = "users:by-dept";

    public List<UserDto> GetActiveByDepartment(int departmentId)
    {
        var keyParams = new { DepartmentId = departmentId, Active = true };

        // 1. Read-through cache
        List<UserDto>? cached = cache.GetList<object, UserDto>(CachePrefix, keyParams);
        if (cached is { Count: > 0 })
            return cached;

        // 2. Miss -> hit the DB
        List<UserDto> fresh = repo.QueryActiveByDepartment(departmentId);

        // 3. Populate cache with a 30-minute TTL (overrides the default 8h)
        cache.SetList(CachePrefix, keyParams, fresh, TimeSpan.FromMinutes(30));
        return fresh;
    }

    public void InvalidateDepartment(int departmentId) =>
        cache.Delete(CachePrefix, new { DepartmentId = departmentId, Active = true });
}
```

Note: the **exact same anonymous object** produces the same SHA256 key — property order inside the object is irrelevant because `KeyGenerator` normalizes the JSON (orders properties alphabetically, drops nulls). This makes invalidation deterministic.

### 4.2 Global cache entry with `NoParams`

```csharp
// Feature flags payload — no input, global scope
private const string FlagsKey = "flags:global";

public FeatureFlags GetFlags()
{
    var flags = cache.GetString<NoParams, FeatureFlags>(
        prefix: string.Empty,
        parameters: NoParams.Instance,
        literalKey: FlagsKey);

    if (flags is not null) return flags;

    flags = LoadFromDatabase();
    cache.SetString<NoParams, FeatureFlags>(
        prefix: string.Empty,
        parameters: NoParams.Instance,
        values: flags,
        expiry: TimeSpan.FromMinutes(5),
        literalKey: FlagsKey);

    return flags;
}
```

Rule: when you pass `literalKey`, the `prefix`/`parameters` arguments are ignored for key derivation. `NoParams.Instance` satisfies the non-null parameters contract.

### 4.3 `IRedisDB` escape hatch — sorted sets

```csharp
public sealed class LeaderboardService(IRedisDB redis)
{
    public async Task<long> IncrementScoreAsync(string userId, double delta)
    {
        return await redis.ExecuteAsync(db =>
            db.SortedSetIncrementAsync("leaderboard:global", userId, delta)
        ).ContinueWith(t => (long)t.Result);
    }

    public IEnumerable<string> GetTop(int n) =>
        redis.Execute(db => db.SortedSetRangeByRank("leaderboard:global", 0, n - 1, Order.Descending))
             .Select(v => v.ToString());
}
```

### 4.4 Append to a list

```csharp
cache.Append(
    prefix:     "audit:user-actions",
    parameters: new { UserId = 42 },
    value:      new AuditEntry(DateTime.UtcNow, "LOGIN"),
    expiry:     TimeSpan.FromHours(2));
```

## 5. Configuration

`appsettings.json`:

```json
{
  "Redis": {
    "Connection": "redis-01.optiplant.local:6379,password=...,ssl=false,abortConnect=false",
    "DBNumber": 0,
    "ExpireHours": 8
  }
}
```

- `Redis:Connection` — StackExchange.Redis connection string. Required.
- `Redis:DBNumber` — logical DB index (0–15 on a default server). Default `0`.
- `Redis:ExpireHours` — default TTL when a caller does not pass `expiry`. Default `8`.

Secrets (password, TLS PFX paths) must come from environment variables — never commit them to `appsettings.*.json`. See the `optiplant-security` skill.

## 6. Rules

- **R1** — Always go through `IRedisCacheStore` first. Only reach for `IRedisDB` when the high-level API genuinely cannot express what you need, and document the reason in a comment.
- **R2** — **Never** build a Redis key with string concatenation. The `KeyGenerator` SHA256 of normalized JSON is what guarantees equivalent params produce equivalent keys across services. Using `literalKey` is the only legitimate escape, and it must be a compile-time constant.
- **R3** — **Never** use a raw `string` value as the `parameters` generic argument without a good reason — the hash will collide with any other call that happens to pass the same string. Prefer an anonymous object like `new { Id = id }`.
- **R4** — Always set a TTL for list-shaped caches. The `SetList`/`Append*` helpers default to 8h from config, but explicitly pass `TimeSpan.FromMinutes(x)` for anything short-lived to avoid polluting memory.
- **R5** — Values are serialized via `Newtonsoft.Json` (`RedisSerializer._jsonSettings` — `NullValueHandling.Ignore`, `ReferenceLoopHandling.Ignore`). Anything you cache must be JSON-serializable. Avoid caching EF navigation-laden entities; map to a flat DTO first.
- **R6** — `IRedisCacheStore` surfaces errors as `RedisException` (or the original exception) with `Data["ErrorDetails"]` populated and a log entry. Callers must let these bubble up — do not swallow them to "fall back to the DB" silently unless explicitly implementing a stampede-guard.
- **R7** — All Redis services are `Singleton`. Do not capture an `IDatabase` reference in a static field; go through `IRedisDB.Execute(...)` every call so the connection lifecycle stays under `IConnectionMultiplexer`.
- **R8** — Prefix discipline: one prefix per **logical dataset**, owned by one service. Cross-service sharing of prefixes is a coupling smell — make a helper and share that instead.

## 7. Anti-patterns

```csharp
// ❌ R2 — hand-built key
string key = $"users:by-dept:{departmentId}:{active}";
db.StringSet(key, JsonConvert.SerializeObject(users));

// ❌ R1 — grabbing IConnectionMultiplexer directly in a service
public MyService(IConnectionMultiplexer mux) { _db = mux.GetDatabase(); }

// ❌ R3 — string as TParams collides between callers
cache.GetString<string, User>("users", "active");

// ❌ R5 — caching an EF entity with navigation properties (serialization blows up or duplicates data)
cache.SetString("user:full", new { Id = id }, dbContext.Users.Include(u => u.Orders).First());

// ❌ R4 — list without explicit TTL when the data is short-lived
cache.SetList("notif:recent", new { UserId = id }, notifications); // default 8h is way too long

// ❌ R6 — silently swallowing to "fall back"
try { return cache.GetList<…>(…); } catch { return repo.Query(); }
```

## 8. Checklist when adding a new Redis-backed feature

1. [ ] Confirm Redis is registered in the target API (`AddRedisServices()` called in `Program.cs`).
2. [ ] Pick a **unique prefix** owned by your service (e.g. `"orders:by-customer"`, not `"data"`).
3. [ ] Define the `parameters` as an anonymous object whose properties uniquely identify the entry — do not include volatile fields like `DateTime.UtcNow`.
4. [ ] Choose a TTL deliberately — pass `TimeSpan.FromMinutes(...)` unless the 8h default is correct.
5. [ ] Add an explicit `Delete(prefix, params)` path whenever there is a mutation that invalidates the entry.
6. [ ] Verify the cached type is a flat DTO, not an EF entity.
7. [ ] If you need commands outside `IRedisCacheStore`, inject `IRedisDB` (not `IConnectionMultiplexer`) and document why in a comment.
8. [ ] Never log the full `connectionString` or the cached payload at `Information` level — see `optiplant-security` R4.

## 9. Related skills

- `optiplant-context` — database access patterns (usually the source you cache from).
- `optiplant-exceptions` — how `RedisException` should flow through `ExceptionHandlingMiddleware`.
- `optiplant-security` — secrets handling for `Redis:Connection`.
