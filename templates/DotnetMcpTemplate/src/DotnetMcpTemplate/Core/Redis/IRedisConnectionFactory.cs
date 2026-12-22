using StackExchange.Redis;

namespace DotnetMcpTemplate.Core.Redis;

/// <summary>
/// Creates the app's one Redis connection. The default reads the REDIS_* settings. Replace it when your Redis needs code to
/// connect (Azure Entra ID, AWS IAM, custom CA certificates, secrets from a vault, ...):
/// <c>services.AddRedisConnectionFactory&lt;MyRedisConnectionFactory&gt;()</c>. See docs/development/redis.md.
/// </summary>
public interface IRedisConnectionFactory
{
    /// <summary>Called once for the app's lifetime, and again only if a previous attempt threw.</summary>
    Task<IConnectionMultiplexer> ConnectAsync(CancellationToken cancellationToken);
}

/// <summary>Connects with the REDIS_* settings (host, port, user, password, database, TLS).</summary>
public sealed class DefaultRedisConnectionFactory(RedisSettings settings) : IRedisConnectionFactory
{
    public async Task<IConnectionMultiplexer> ConnectAsync(CancellationToken cancellationToken) =>
        await ConnectionMultiplexer.ConnectAsync(RedisConfiguration.Build(settings));
}
