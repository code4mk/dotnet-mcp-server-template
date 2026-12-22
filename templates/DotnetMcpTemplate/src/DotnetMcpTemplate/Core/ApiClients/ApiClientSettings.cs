using System.ComponentModel.DataAnnotations;
using DotnetMcpTemplate.Core.Common.Settings;

namespace DotnetMcpTemplate.Core.ApiClients;

public static class ApiAuthTypes
{
    public const string None = "none";
    public const string Bearer = "bearer";
    public const string ApiKey = "api_key";
    public const string Basic = "basic";
    public const string ClientCredentials = "client_credentials";

    /// <summary>The signed-in user's IdP access token (oidc provider only).</summary>
    public const string User = "user";
}

/// <summary>
/// Settings of one data source, read from environment variables with a prefix, e.g. prefix CRM: CRM_BASE_URL plus
/// the credentials of the auth its registration asks for (CRM_API_KEY, ...). Validated at startup with the variable
/// names. Timeouts, retries and default headers are not settings: see <see cref="ApiClientRegistration"/>.
/// </summary>
public sealed class ApiClientSettings : IValidatableObject
{
    [ConfigurationKeyName("_BASE_URL")]
    [Required, Url]
    public string BaseUrl { get; init; } = string.Empty;

    [ConfigurationKeyName("_TOKEN")]
    public string? Token { get; init; }

    [ConfigurationKeyName("_API_KEY")]
    public string? ApiKey { get; init; }

    [ConfigurationKeyName("_API_KEY_HEADER")]
    public string ApiKeyHeader { get; init; } = "X-Api-Key";

    [ConfigurationKeyName("_USERNAME")]
    public string? Username { get; init; }

    [ConfigurationKeyName("_PASSWORD")]
    public string? Password { get; init; }

    [ConfigurationKeyName("_TOKEN_URL")]
    public string? TokenUrl { get; init; }

    [ConfigurationKeyName("_CLIENT_ID")]
    public string? ClientId { get; init; }

    [ConfigurationKeyName("_CLIENT_SECRET")]
    public string? ClientSecret { get; init; }

    [ConfigurationKeyName("_SCOPE")]
    public string? Scope { get; init; }

    /// <summary>Set by the registration: the env prefix, e.g. SAMPLE_API.</summary>
    public string Prefix { get; internal set; } = string.Empty;

    /// <summary>Set by the registration: the auth its <c>AddApiClient</c> call asked for.</summary>
    public string Auth { get; internal set; } = ApiAuthTypes.None;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        string Key(string suffix) => Prefix + suffix;

        switch (Auth)
        {
            case ApiAuthTypes.Bearer when string.IsNullOrWhiteSpace(Token):
                yield return new($"{Key("_TOKEN")}: required by the bearer auth of this client.");
                break;
            case ApiAuthTypes.ApiKey when string.IsNullOrWhiteSpace(ApiKey):
                yield return new($"{Key("_API_KEY")}: required by the api_key auth of this client.");
                break;
            case ApiAuthTypes.Basic when string.IsNullOrWhiteSpace(Username):
                yield return new($"{Key("_USERNAME")}: required by the basic auth of this client.");
                break;
            case ApiAuthTypes.ClientCredentials:
                if (!Uri.TryCreate(TokenUrl, UriKind.Absolute, out _))
                {
                    yield return new($"{Key("_TOKEN_URL")}: an absolute URL is required by the client_credentials auth of this client.");
                }

                if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret))
                {
                    yield return new($"{Key("_CLIENT_ID")} and {Key("_CLIENT_SECRET")}: required by the client_credentials auth of this client.");
                }

                break;
        }
    }
}
