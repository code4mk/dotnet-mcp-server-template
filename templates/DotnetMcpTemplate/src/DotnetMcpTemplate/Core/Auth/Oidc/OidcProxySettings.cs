using System.ComponentModel.DataAnnotations;

namespace DotnetMcpTemplate.Core.Auth.Oidc;

/// <summary>
/// The OAuth proxy: this server acts as the OAuth authorization server for MCP clients. Sign-ins are kept in Redis
/// (REDIS_HOST and the other REDIS_* settings, see Core/Redis).
/// </summary>
public sealed class OidcProxySettings
{
    /// <summary>Signs server tokens and encrypts stored IdP tokens. Rotating it signs everyone out.</summary>
    [ConfigurationKeyName("AUTH_TOKEN_SIGNING_KEY")]
    [Required, MinLength(32)]
    public string TokenSigningKey { get; init; } = string.Empty;

    /// <summary>How long an unused dynamic client registration is kept. Every token request extends it.</summary>
    [ConfigurationKeyName("AUTH_CLIENT_REGISTRATION_DAYS")]
    [Range(1, 3650)]
    public int ClientRegistrationDays { get; init; } = 90;
}
