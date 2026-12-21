using System.ComponentModel.DataAnnotations;

namespace DotnetMcpTemplate.Core.Redis;

/// <summary>
/// Used by the default <see cref="IRedisConnectionFactory"/>. Registered only when Redis is used (the oidc auth
/// provider, or <c>services.AddAppRedis(...)</c>), so apps without Redis need no values.
/// </summary>
public sealed class RedisSettings : IValidatableObject
{
    /// <summary>Host name, or several comma-separated for a cluster: <c>node1,node2:6380,node3</c>.</summary>
    [ConfigurationKeyName("REDIS_HOST")]
    [Required]
    public string Host { get; init; } = "localhost";

    /// <summary>Port for hosts that don't carry one.</summary>
    [ConfigurationKeyName("REDIS_PORT")]
    [Range(1, 65535)]
    public int Port { get; init; } = 6379;

    /// <summary>ACL user. Empty = the default user (password only).</summary>
    [ConfigurationKeyName("REDIS_USER")]
    public string? User { get; init; }

    [ConfigurationKeyName("REDIS_PASSWORD")]
    public string? Password { get; init; }

    [ConfigurationKeyName("REDIS_DATABASE")]
    [Range(0, 255)]
    public int Database { get; init; }

    /// <summary>TLS (<c>rediss</c>): required by most managed Redis services.</summary>
    [ConfigurationKeyName("REDIS_SSL")]
    public bool Ssl { get; init; }

    /// <summary>Redis Cluster: the other nodes are discovered from the ones in REDIS_HOST, and there is one database.</summary>
    [ConfigurationKeyName("REDIS_CLUSTER")]
    public bool Cluster { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Cluster && Database != 0)
        {
            yield return new ValidationResult("REDIS_DATABASE: must be 0 when REDIS_CLUSTER=true.");
        }
    }
}
