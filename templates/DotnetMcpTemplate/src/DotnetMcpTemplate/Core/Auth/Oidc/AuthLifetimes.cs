namespace DotnetMcpTemplate.Core.Auth.Oidc;

/// <summary>
/// How long the proxy's own state lives. The access token this server issues is not here: it expires with the IdP's
/// token (see <see cref="TokenIssuer"/>).
/// </summary>
public static class AuthLifetimes
{
    /// <summary>A sign-in ends after this long WITHOUT using the server; every refresh starts the period again.</summary>
    public static readonly TimeSpan Session = TimeSpan.FromDays(30);

    /// <summary>
    /// Refresh tokens rotate (single use). For this long after a refresh the old one returns the same new tokens
    /// again, so concurrent refreshes and retries after a lost response don't sign the user out.
    /// </summary>
    public static readonly TimeSpan RefreshReuse = TimeSpan.FromSeconds(30);

    /// <summary>A user's consent for a client is remembered this long.</summary>
    public static readonly TimeSpan Consent = TimeSpan.FromDays(30);
}
