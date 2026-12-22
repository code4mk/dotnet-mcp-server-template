using StackExchange.Redis;

namespace DotnetMcpTemplate.Core.Redis;

/// <summary>
/// Turns <see cref="RedisSettings"/> into <see cref="ConfigurationOptions"/>. Custom factories can start from it and
/// add what their vendor needs: <c>var options = RedisConfiguration.Build(settings);</c>
/// </summary>
public static class RedisConfiguration
{
    /// <summary>
    /// One endpoint per host in REDIS_HOST, each with its own port or REDIS_PORT. The connection doesn't fail at
    /// startup while Redis is unreachable; it keeps retrying in the background.
    /// </summary>
    public static ConfigurationOptions Build(RedisSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.Host);

        var hosts = settings.Host.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var options = new ConfigurationOptions
        {
            AbortOnConnectFail = false,
            Ssl = settings.Ssl,
            DefaultDatabase = settings.Cluster ? null : settings.Database,   // a cluster has one database
            SslHost = settings.Ssl ? hosts[0].Split(':')[0] : null,
        };

        foreach (var host in hosts)
        {
            options.EndPoints.Add(host.Contains(':') ? host : $"{host}:{settings.Port}");
        }

        if (!string.IsNullOrWhiteSpace(settings.User))
        {
            options.User = settings.User;
        }

        if (!string.IsNullOrWhiteSpace(settings.Password))
        {
            options.Password = settings.Password;
        }

        return options;
    }
}
