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

    [ConfigurationKeyName("AUTH_TOKEN_LIFETIME_MINUTES")]
    [Range(1, 1440)]
    public int TokenLifetimeMinutes { get; init; } = 60;

    /// <summary>
    /// How long a user stays signed in without using the server. Every refresh starts the period again, so an active
    /// user never has to sign in again.
    /// </summary>
    [ConfigurationKeyName("AUTH_REFRESH_TOKEN_LIFETIME_DAYS")]
    [Range(1, 365)]
    public int RefreshTokenLifetimeDays { get; init; } = 30;

    /// <summary>
    /// Refresh tokens rotate (single use). For this many seconds after a refresh, the old refresh token returns the same
    /// new tokens again, so concurrent refreshes and retries after a lost response don't sign the user out. 0 = off.
    /// </summary>
    [ConfigurationKeyName("AUTH_REFRESH_REUSE_SECONDS")]
    [Range(0, 300)]
    public int RefreshReuseSeconds { get; init; } = 30;

    /// <summary>Remember consent per client for N days (0 = always ask).</summary>
    [ConfigurationKeyName("AUTH_CONSENT_REMEMBER_DAYS")]
    [Range(0, 365)]
    public int ConsentRememberDays { get; init; } = 30;

    /// <summary>How long an unused dynamic client registration is kept. Every token request extends it.</summary>
    [ConfigurationKeyName("AUTH_CLIENT_REGISTRATION_DAYS")]
    [Range(1, 3650)]
    public int ClientRegistrationDays { get; init; } = 90;
}
