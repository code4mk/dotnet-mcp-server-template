using System.ComponentModel.DataAnnotations;
using DotnetMcpTemplate.Core.Common.Settings;

namespace DotnetMcpTemplate.Core.Auth.Oidc;

/// <summary>Your identity provider (any OIDC IdP). Registered only when AUTH_ENABLE=true.</summary>
public sealed class OidcSettings : IValidatableObject
{
    /// <summary>The IdP's discovery document, e.g. https://login.example.com/.well-known/openid-configuration.</summary>
    [ConfigurationKeyName("OIDC_DISCOVERY_URL")]
    [Required, Url]
    public string DiscoveryUrl { get; init; } = string.Empty;

    [ConfigurationKeyName("OIDC_CLIENT_ID")]
    [Required]
    public string ClientId { get; init; } = string.Empty;

    /// <summary>Empty = public client (PKCE only).</summary>
    [ConfigurationKeyName("OIDC_CLIENT_SECRET")]
    public string? ClientSecret { get; init; }

    [ConfigurationKeyName("OIDC_CLIENT_AUTH_METHOD")]
    [AllowedValues("client_secret_basic", "client_secret_post")]
    public string ClientAuthMethod { get; init; } = "client_secret_basic";

    /// <summary>Scopes requested from the IdP, comma-separated. Must include openid.</summary>
    [ConfigurationKeyName("OIDC_SCOPES")]
    [Required]
    public string Scopes { get; init; } = "openid,profile,email";

    /// <summary>Call the IdP's userinfo endpoint at sign-in; its claims win over the ID token's.</summary>
    [ConfigurationKeyName("OIDC_USERINFO")]
    public bool UserInfo { get; init; }

    public IReadOnlyList<string> ScopeList => Scopes.SplitList();

    public bool HasClientSecret => !string.IsNullOrWhiteSpace(ClientSecret);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ScopeList.Contains("openid", StringComparer.Ordinal))
        {
            yield return new ValidationResult("OIDC_SCOPES: must include openid.");
        }
    }
}
