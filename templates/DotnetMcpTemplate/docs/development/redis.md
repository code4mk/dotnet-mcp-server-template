# Redis

Redis holds the sign-ins, so the server needs one unless authentication is off (`AUTH_ENABLE=false`).
Your own code can use it too, for a shared cache, locks or rate limits.
The app has **one Redis connection** (StackExchange.Redis), used by the auth store and by your code alike, and **one
place to decide how it connects**: `IRedisConnectionFactory`.

```text
Core/Redis/
├── IRedisConnectionFactory.cs   the extension point + DefaultRedisConnectionFactory (REDIS_*)
├── RedisConfiguration.cs        REDIS_* → ConfigurationOptions (reuse it in your factory)
├── RedisConnection.cs           the shared connection, created on first use, retried after a failed connect
├── RedisHealthCheck.cs          "redis" in GET /health
└── RedisSetup.cs                AddAppRedis(), AddRedisConnectionFactory<T>()
```

## With settings: nothing to write

```bash
REDIS_HOST=my-cache.example.com
REDIS_PORT=6380
REDIS_PASSWORD=...
REDIS_SSL=true
```

| Variable | Default | Purpose |
| --- | --- | --- |
| `REDIS_HOST` | `localhost` | One host, or several comma-separated: `node1,node2:6380,node3`. A host may carry its own port |
| `REDIS_PORT` | `6379` | Port for the hosts that don't carry one |
| `REDIS_USER` | | ACL user. Empty = the default user |
| `REDIS_PASSWORD` | | Password or auth string |
| `REDIS_DATABASE` | `0` | Database to select. Must stay `0` with `REDIS_CLUSTER=true` |
| `REDIS_SSL` | `false` | TLS, with the first host as the certificate name. Required by most managed services |
| `REDIS_CLUSTER` | `false` | Redis Cluster: the other nodes are discovered from `REDIS_HOST`, and no database is selected |

The connection doesn't fail at startup while Redis is unreachable; it keeps retrying, and `GET /health` reports
`redis` as unhealthy (HTTP 503) until it's back. Anything these settings don't cover — Sentinel's `serviceName`, a
proxy, tuned timeouts — goes in your own factory below, which builds `ConfigurationOptions` directly:
[StackExchange.Redis configuration](https://stackexchange.github.io/StackExchange.Redis/Configuration).

## With code: your own factory

When connecting needs code (tokens instead of passwords, secrets from a vault, custom certificates), implement
`IRedisConnectionFactory` and register it. Nothing else changes: the auth store, the health check and your code all
use the connection your factory returns.

```csharp
// Integrations/Redis/MyRedisConnectionFactory.cs
public sealed class MyRedisConnectionFactory(RedisSettings settings) : IRedisConnectionFactory
{
    public async Task<IConnectionMultiplexer> ConnectAsync(CancellationToken cancellationToken)
    {
        var options = RedisConfiguration.Build(settings);   // start from the REDIS_* settings (or build from scratch)
        // ... vendor-specific setup ...
        return await ConnectionMultiplexer.ConnectAsync(options);
    }
}
```

```csharp
// Integrations/IntegrationsSetup.cs
services.AddRedisConnectionFactory<MyRedisConnectionFactory>();
```

Inject what you need (settings classes, `ILogger<T>`, SDK clients); the factory is a singleton and is called once,
or again only after a failed attempt. Add the vendor's NuGet package to `Directory.Packages.props`.

### Examples

The vendor calls below are sketches: check each SDK's docs for the version you use.

**Azure Cache for Redis / Azure Managed Redis with Microsoft Entra ID** (no password; the token is refreshed by the
package), with `Microsoft.Azure.StackExchangeRedis` and `Azure.Identity`:

```csharp
var options = RedisConfiguration.Build(settings);                    // REDIS_HOST=my-cache.redis.cache.windows.net, REDIS_SSL=true
await options.ConfigureForAzureWithTokenCredentialAsync(new DefaultAzureCredential());
return await ConnectionMultiplexer.ConnectAsync(options);
```

**AWS ElastiCache / MemoryDB with an RBAC user from Secrets Manager**, with `AWSSDK.SecretsManager`:

```csharp
var secret = await secrets.GetSecretValueAsync(new GetSecretValueRequest { SecretId = "prod/redis" }, cancellationToken);
var credentials = JsonSerializer.Deserialize<RedisCredentials>(secret.SecretString)!;   // { "user": ..., "password": ... }

var options = RedisConfiguration.Build(settings);                    // REDIS_HOST=my-cluster.xxxxxx.cache.amazonaws.com
options.User = credentials.User;
options.Password = credentials.Password;
return await ConnectionMultiplexer.ConnectAsync(options);
```

IAM authentication works the same way with a generated token as the password; tokens are short-lived, so also
re-create the connection before they expire.

**Google Cloud Memorystore with in-transit encryption** (AUTH string + the instance's CA certificate):

```csharp
var options = RedisConfiguration.Build(settings);                    // REDIS_HOST=10.0.0.3, REDIS_PORT=6378, REDIS_SSL=true
options.TrustIssuer("/secrets/memorystore-server-ca.pem");
return await ConnectionMultiplexer.ConnectAsync(options);
```

**Self-hosted with client certificates (mutual TLS):**

```csharp
var options = RedisConfiguration.Build(settings);
options.CertificateSelection += (_, _, _, _, _) => X509Certificate2.CreateFromPemFile("/certs/client.pem", "/certs/client.key");
options.TrustIssuer("/certs/ca.pem");
return await ConnectionMultiplexer.ConnectAsync(options);
```

Settings your factory needs (secret ids, certificate paths) go in a settings class like any other; see
[configuration](configuration-and-environments.md#typed-settings).

## Using Redis in your code

```csharp
// Integrations/IntegrationsSetup.cs: only needed when AUTH_ENABLE=false
services.AddAppRedis(configuration);
```

```csharp
public sealed class QuoteCache(RedisConnection redis)
{
    public async Task<string?> GetAsync(string symbol)
    {
        var db = await redis.GetDatabaseAsync();
        return await db.StringGetAsync($"quote:{symbol}");
    }
}
```

Inject `RedisConnection` in async code, or `IConnectionMultiplexer` directly. Use a key prefix per feature;
the auth store uses `mcp-auth:`.

## Operations

- **Several instances** share one Redis and need the same `AUTH_TOKEN_SIGNING_KEY` on every instance.
- **Persistence:** sign-ins live in Redis. Use a Redis with persistence or replication, or everyone signs in again
  after a Redis restart.
- **Health:** `GET /health` includes `redis` whenever Redis is registered. Point your load balancer or orchestrator at it.
- **Security:** use TLS (`REDIS_SSL=true`) and a password, ACL user or token outside local development.
- **Sentinel:** set `ConfigurationOptions.ServiceName` in your own factory; the settings above cover single nodes and clusters.
