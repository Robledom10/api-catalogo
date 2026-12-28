---
name: optiplant-websocket
description: "Use when: adding a realtime endpoint, broadcasting notifications, managing WebSocket connections/groups, writing a IWebSocketMessageHandler, or wiring UseOptiplantWebSocket in an Optiplant .NET backend. Covers: IWebSocketService, IConnectionManager, IWebSocketMessageHandler, IWebSocketConnection, WebSocketMiddleware, WebSocketHeartbeatService and WebSocketServiceOptions. Trigger keywords: WebSocket, IWebSocketService, ConnectionManager, IWebSocketMessageHandler, broadcast, heartbeat, WS handler, realtime, SendToUserAsync, SendToGroupAsync."
---

# Optiplant.Core — WebSocket

The `Optiplant.Core.Services.WebSocket` namespace provides a middleware-driven WebSocket stack that consumers extend by implementing `IWebSocketMessageHandler` per endpoint path. Application code never touches `System.Net.WebSockets.WebSocket` directly — it goes through `IWebSocketConnection`, `IWebSocketService` and `IConnectionManager`.

## 1. When to use / When NOT to use

**Use it** for:
- Server → client notifications (alerts, toasts, live dashboards).
- Bidirectional streams scoped to a single API instance (chat, live collaboration within one node).
- Group broadcasts (e.g. everybody in `"dept:42"`).

**Do NOT use it** for:
- Fire-and-forget one-shot events — publish to a message bus instead.
- Cross-instance broadcast in a multi-node deployment — **`ConnectionManager` is in-memory**, a broadcast only reaches clients attached to the local process. A Redis pub/sub backplane is **not** provided by the framework today; this is a known limitation (see §6 R8).
- Anything requiring message durability or replay after disconnect — WebSocket messages are lost when the socket closes.

## 2. Public API surface

**Architecture** (`Services/WebSocket/`):

```
HTTP upgrade
    └─ WebSocketMiddleware            (Middleware/WebSocketMiddleware.cs)
         ├─ authenticates (JWT)
         ├─ builds a IWebSocketConnection (WebSocketConnectionWrapper)
         ├─ registers it in IConnectionManager (singleton, in-memory)
         ├─ resolves the IWebSocketMessageHandler for the path
         └─ drives OnConnected / OnMessageReceived / OnDisconnected / OnError
```

**`IWebSocketService`** (`Services/WebSocket/Interfaces/IWebSocketService.cs`) — the façade you inject into application services:

```csharp
public interface IWebSocketService
{
    IConnectionManager Connections { get; }
    Task SendAsync(string connectionId, WebSocketMessage message, CancellationToken ct = default);
    Task SendToUserAsync(string userId, WebSocketMessage message, string? path = null, CancellationToken ct = default);
    Task SendToGroupAsync(string path, string groupName, WebSocketMessage message, CancellationToken ct = default);
    Task BroadcastAsync(WebSocketMessage message, string? path = null, CancellationToken ct = default);
    Task CloseConnectionAsync(string connectionId, WebSocketCloseReason reason = WebSocketCloseReason.NormalClosure, CancellationToken ct = default);
    Task CloseUserConnectionsAsync(string userId, WebSocketCloseReason reason = WebSocketCloseReason.NormalClosure, string? path = null, CancellationToken ct = default);
}
```

**`IConnectionManager`** (`Services/WebSocket/Interfaces/IConnectionManager.cs`) — the in-memory registry (singleton). Exposes:
- Connection ops: `Add`, `Remove`, `GetById`, `GetByUserId`, `GetByPath`, `GetAll`.
- Group ops: `JoinGroup`, `LeaveGroup`, `LeaveAllGroups`, `GetGroupMembers`, `GetConnectionGroups`. Groups are **path-scoped** — `"dept:42"` in `/ws/notifications` is a different set from `"dept:42"` in `/ws/chat`.
- Send ops: `SendToConnectionAsync`, `SendToUserAsync`, `SendToGroupAsync`, `BroadcastAsync`.
- Metrics: `GetConnectionCount`, `GetGroupCount`, `TotalMessagesReceived`, `TotalMessagesSent`, `TotalConnectionsAccepted`, `TotalConnectionsClosed`.

**`IWebSocketMessageHandler`** (consumer implements one per path):

```csharp
public interface IWebSocketMessageHandler
{
    Task OnConnectedAsync(IWebSocketConnection connection);
    Task OnMessageReceivedAsync(IWebSocketConnection connection, WebSocketMessage message);
    Task OnDisconnectedAsync(string connectionId, WebSocketCloseReason reason);
    Task OnErrorAsync(IWebSocketConnection connection, Exception exception);
}
```

**`IWebSocketConnection`** — a single live connection with `ConnectionId`, `UserId`, `Path`, `ConnectedAt`, `State`, `Groups`, `IsAuthenticated`, `SendAsync`, `CloseAsync`. Framework messages starting with `$system.` (e.g. `$system.join_group`) are intercepted by the middleware and never reach `OnMessageReceivedAsync`.

**`WebSocketMessage`** — `Type : string` + `Payload : JsonElement?`, with `GetPayload<T>()` / `GetPayloadRaw()` helpers.

**`WebSocketCloseReason`** — `NormalClosure, AuthenticationFailed, AuthenticationTimeout, AuthenticationRequired, BackpressureLimitExceeded, PingTimeout, ServerShutdown, MaxConnectionsExceeded, ProtocolError, InternalError`.

**Exceptions** (`Services/WebSocket/Exceptions/`) — all inherit from `AppException`:
- `WebSocketAuthenticationException`
- `WebSocketMaxConnectionsException` (carries `CurrentConnections`, `MaxConnections`, `Path`)
- `WebSocketBackpressureException` (carries `ConnectionId`, `PendingMessages`, `MaxPendingMessages`)
- `WebSocketConnectionException`, `WebSocketSerializationException`

## 3. Registration & DI

Two calls are required — DI plus middleware wiring:

```csharp
// Program.cs — services
builder.Services.AddOptiplantCore();
builder.Services.AddOptiplantWebSocket(opts =>
{
    opts.MaxConnections            = 2_000;
    opts.MaxPendingMessages        = 100;
    opts.PingIntervalSeconds       = 30;
    opts.ConnectionTimeoutSeconds  = 120;
    opts.RequireAuthentication     = true;
});
builder.Services.AddWebSocketHandler<NotificationHandler>("/ws/notifications");
builder.Services.AddWebSocketHandler<ChatHandler>("/ws/chat");

// Program.cs — pipeline
var app = builder.Build();
app.UseOptiplantCore();
app.UseOptiplantWebSocket();   // MUST come before MapControllers()
app.MapControllers();
```

From `Services/WebSocket/Extensions/WebSocketServiceExtensions.cs`:
- `IWebSocketSerializer` → `Singleton` (`DefaultWebSocketSerializer`).
- `IConnectionManager` → `Singleton`.
- `IWebSocketService` → `Singleton`.
- `WebSocketHeartbeatService` → `HostedService` (started automatically, **never instantiated by hand**).
- Per-handler registration: the handler itself is `Scoped`, plus a `WebSocketHandlerRegistration(path, type)` is added as `Singleton` so the middleware can resolve it per path.

## 4. Usage patterns

### 4.1 Canonical notification handler

```csharp
public sealed class NotificationHandler(
    ILogger<NotificationHandler> logger,
    IConnectionManager connections) : IWebSocketMessageHandler
{
    public Task OnConnectedAsync(IWebSocketConnection connection)
    {
        // Auto-join a department-scoped group based on JWT claims (UserId populated by middleware)
        if (!string.IsNullOrEmpty(connection.UserId) &&
            int.TryParse(connection.UserId, out _))
        {
            var dept = ResolveDepartment(connection.UserId);
            connections.JoinGroup(connection.ConnectionId, $"dept:{dept}");
        }

        logger.LogDebug("WS connected {ConnId} user={UserId} path={Path}",
            connection.ConnectionId, connection.UserId, connection.Path);
        return Task.CompletedTask;
    }

    public async Task OnMessageReceivedAsync(IWebSocketConnection connection, WebSocketMessage message)
    {
        switch (message.Type)
        {
            case "ack":
                var ack = message.GetPayload<AckPayload>();
                // ... persist ack
                break;

            default:
                await connection.SendAsync(new WebSocketMessage
                {
                    Type    = "error",
                    Payload = System.Text.Json.JsonSerializer.SerializeToElement(new { reason = "unknown_type" })
                });
                break;
        }
    }

    public Task OnDisconnectedAsync(string connectionId, WebSocketCloseReason reason)
    {
        logger.LogDebug("WS disconnected {ConnId} reason={Reason}", connectionId, reason);
        return Task.CompletedTask;
    }

    public Task OnErrorAsync(IWebSocketConnection connection, Exception exception)
    {
        logger.LogError(exception, "WS error on {ConnId}", connection.ConnectionId);
        return Task.CompletedTask;
    }

    private static int ResolveDepartment(string userId) => /* lookup */ 0;
}
```

### 4.2 Broadcasting an alert from an application service

```csharp
public sealed class AlertPublisher(IWebSocketService ws)
{
    public Task AlertDepartmentAsync(int departmentId, string title, string body) =>
        ws.SendToGroupAsync(
            path:      "/ws/notifications",
            groupName: $"dept:{departmentId}",
            message:   new WebSocketMessage
            {
                Type    = "alert",
                Payload = JsonSerializer.SerializeToElement(new { title, body, at = DateTime.UtcNow })
            });

    public Task AlertEveryoneAsync(string title) =>
        ws.BroadcastAsync(
            new WebSocketMessage { Type = "alert", Payload = JsonSerializer.SerializeToElement(new { title }) },
            path: "/ws/notifications");

    public Task AlertUserAsync(string userId, string body) =>
        ws.SendToUserAsync(userId,
            new WebSocketMessage { Type = "alert", Payload = JsonSerializer.SerializeToElement(new { body }) });
}
```

### 4.3 Kick a user out (e.g. on role revocation)

```csharp
await _ws.CloseUserConnectionsAsync(
    userId: "42",
    reason: WebSocketCloseReason.AuthenticationFailed);
```

## 5. Configuration — `WebSocketServiceOptions`

```csharp
public class WebSocketServiceOptions
{
    public int    BufferSize                 { get; set; } = 4096;
    public int    PingIntervalSeconds        { get; set; } = 30;
    public int    ConnectionTimeoutSeconds   { get; set; } = 120;
    public int    MaxConnections             { get; set; } = 1000;
    public int    MaxPendingMessages         { get; set; } = 100;
    public bool   EnableDetailedLogging      { get; set; } = false;
    public bool   RequireAuthentication      { get; set; } = true;
    public int    AuthenticationTimeoutSeconds { get; set; } = 5;
    public Type?  SerializerType             { get; set; }
    public int    CleanupIntervalSeconds     { get; set; } = 60;
}
```

- `MaxConnections` → when exceeded, the middleware throws `WebSocketMaxConnectionsException` and closes the upgrade with reason `MaxConnectionsExceeded`.
- `MaxPendingMessages` → per-connection backpressure. When exceeded, `WebSocketBackpressureException` is raised and the connection is closed with `BackpressureLimitExceeded`.
- `PingIntervalSeconds` / `ConnectionTimeoutSeconds` → drive `WebSocketHeartbeatService`. A client that stops responding is closed with `PingTimeout`.
- `RequireAuthentication = true` → the middleware expects a JWT (see `optiplant-auth`) and `connection.UserId` will be populated.

## 6. Rules

- **R1** — Never touch `HttpContext.WebSockets.AcceptWebSocketAsync()` directly in application code. The middleware owns the upgrade and the connection lifecycle.
- **R2** — Handlers are invoked **scoped per connection lifecycle**; they must be effectively stateless. Never store mutable state in handler fields — store it in `IConnectionManager` groups or in an external store (Redis / DB).
- **R3** — Always call `app.UseOptiplantWebSocket()` **before** `app.MapControllers()`. Forgetting it means upgrades 404. It must also come **after** `app.UseOptiplantCore()` so correlation id and exception handling are in place.
- **R4** — Do not instantiate `WebSocketHeartbeatService` manually — it is registered as a `HostedService` by `AddOptiplantWebSocket` and is driven by the runtime.
- **R5** — Before calling `connection.SendAsync` from a long-running loop, check `connection.State == WebSocketState.Open` (or catch the resulting exception). A closed socket raises; the middleware will not magically resurrect it.
- **R6** — Use the right addressing primitive: **`connectionId`** for a single tab, **`userId`** for all tabs of one user, **groups** for logical fan-out (department, room, tenant). Groups are path-scoped — a join in `/ws/chat` does not affect `/ws/notifications`.
- **R7** — Messages with `Type` starting with `$system.` are reserved for the middleware (join group, leave group, ping/pong). Never publish application messages in that namespace from the server and never expect them in `OnMessageReceivedAsync`.
- **R8** — **Scaling caveat**: `ConnectionManager` is in-memory. In a multi-replica deployment, `BroadcastAsync` / `SendToGroupAsync` only reach clients attached to the current process. Until a backplane (Redis pub/sub) is added to the framework, deployments that need cross-instance fan-out must either pin WebSocket clients to a single replica (sticky routing) or publish through an external bus and re-emit locally.
- **R9** — All framework errors are `AppException` subclasses. Let them bubble — do not `try/catch (Exception)` inside a handler except to log and rethrow (`throw;`, never `throw ex;`).

## 7. Anti-patterns

```csharp
// ❌ R1 — manual upgrade
app.Use(async (ctx, next) => {
    if (ctx.WebSockets.IsWebSocketRequest) {
        var ws = await ctx.WebSockets.AcceptWebSocketAsync();
        // ... bespoke loop
    }
});

// ❌ R2 — mutable state in a handler field
public sealed class ChatHandler : IWebSocketMessageHandler
{
    private readonly Dictionary<string, string> _nicknames = new(); // lost on DI scope change, leaks across connections
}

// ❌ R3 — wrong pipeline order
app.MapControllers();
app.UseOptiplantWebSocket(); // too late — upgrade routes return 404

// ❌ R4 — hand-spawning the heartbeat
var heartbeat = new WebSocketHeartbeatService(...);
_ = heartbeat.StartAsync(default);

// ❌ R5 — blind send on a closed connection
while (true)
{
    await Task.Delay(1000);
    await connection.SendAsync(msg); // throws once the client vanishes
}

// ❌ R6 — broadcasting when you meant a single user
await _ws.BroadcastAsync(new WebSocketMessage { Type = "private-dm", ... });

// ❌ R7 — poaching the $system namespace
await connection.SendAsync(new WebSocketMessage { Type = "$system.my-app-event" });

// ❌ R9 — throw ex destroys the stack trace
catch (Exception ex) { _log.LogError(ex, "x"); throw ex; }
```

## 8. Checklist when adding a new WebSocket endpoint

1. [ ] Create a handler class implementing `IWebSocketMessageHandler` and register it with `AddWebSocketHandler<T>("/ws/<name>")`.
2. [ ] `AddOptiplantWebSocket(opts => ...)` is called **exactly once** in `Program.cs` with tuned `MaxConnections` / `MaxPendingMessages`.
3. [ ] `app.UseOptiplantWebSocket()` comes after `UseOptiplantCore()` and before `MapControllers()`.
4. [ ] Handler fields are immutable (`readonly`) and only used for injected dependencies, not per-connection state.
5. [ ] Per-connection state lives in groups (`IConnectionManager.JoinGroup`) or an external store.
6. [ ] All `connection.SendAsync` calls either catch/log or happen from `OnMessageReceivedAsync` where the connection is known to be open.
7. [ ] Addressing choice is documented: `connectionId` vs `userId` vs group.
8. [ ] If deployment is multi-replica, confirm the feature does not rely on cross-instance broadcast (R8) or accept sticky routing.
9. [ ] New error cases are `AppException` subclasses with distinct `ErrorCode`s (see `optiplant-exceptions`).

## 9. Related skills

- `optiplant-auth` — JWT validation for `RequireAuthentication = true` and how `connection.UserId` is populated.
- `optiplant-exceptions` — `AppException` hierarchy that WebSocket errors inherit from.
- `optiplant-di-registration` — lifetime rules and `OptiplantCoreExtensions` entry point.
- `optiplant-redis` — would be the backplane of choice if/when cross-instance broadcast is added (see R8).
