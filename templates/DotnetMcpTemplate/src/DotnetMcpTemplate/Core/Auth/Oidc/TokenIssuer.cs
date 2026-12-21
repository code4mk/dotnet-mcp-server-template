using System.Text.Json;
using System.Text.Json.Nodes;
using DotnetMcpTemplate.Core.Common.Settings;
using DotnetMcpTemplate.Core.Mcp;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DotnetMcpTemplate.Core.Auth.Oidc;

/// <summary>
/// Issues the server's access tokens: a JWT (HS256) with the merged identity's core claims, the granted scopes and
/// whatever the registered <see cref="ITokenClaimsEnricher"/>s add. Audience = the MCP URL, issuer = APP_URL.
/// A token expires with the IdP's access token, so a client never holds one longer than the sign-in behind it.
/// </summary>
public sealed class TokenIssuer(
    AuthCrypto crypto,
    AppSettings app,
    McpSettings mcp,
    TimeProvider time,
    IServiceScopeFactory scopeFactory)
{
    private static readonly string[] StandardClaims =
    [
        AppClaims.Name, AppClaims.Email, AppClaims.EmailVerified, AppClaims.PreferredUsername, AppClaims.Picture,
        "given_name", "family_name", "locale",
    ];

    /// <summary>When the IdP sends no expires_in, or its access token has already expired.</summary>
    private static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(60);

    /// <summary>A token shorter than this would expire before the client could use it; longer than this is kept short.</summary>
    private static readonly TimeSpan MinimumLifetime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaximumLifetime = TimeSpan.FromHours(24);

    private readonly JsonWebTokenHandler _handler = new();

    public async Task<IssuedAccessToken> CreateAccessTokenAsync(UserSession session, IReadOnlyList<string> scopes, TokenIssue reason, CancellationToken cancellationToken)
    {
        var merged = JsonNode.Parse(session.MergedClaimsJson)!.AsObject();
        var now = time.GetUtcNow().UtcDateTime;
        var lifetime = LifetimeFor(session);

        var claims = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [AppClaims.Subject] = session.Subject,
            [AppClaims.SessionId] = session.Id,
            [AppClaims.ClientId] = session.ClientId,
            [AppClaims.IdentityProvider] = session.Issuer,
            [AppClaims.Scope] = string.Join(' ', scopes),
            ["jti"] = AuthCrypto.RandomToken(16),
        };

        foreach (var name in StandardClaims)
        {
            if (merged.TryGetPropertyValue(name, out var value) && value is not null)
            {
                claims[name] = JsonSerializer.SerializeToElement(value);
            }
        }

        await EnrichAsync(session, scopes, reason, merged, claims, cancellationToken);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = app.PublicUrl,
            Audience = app.PublicUrl + mcp.NormalizedPath,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.Add(lifetime),
            Claims = claims,
            SigningCredentials = new SigningCredentials(crypto.AccessTokenKey, SecurityAlgorithms.HmacSha256),
        });

        return new IssuedAccessToken(token, lifetime);
    }

    /// <summary>
    /// What is left of the IdP's access token. The IdP token is refreshed on demand when a tool calls an API as the
    /// user, so a sign-in outlives it; a client simply refreshes its own token as well.
    /// </summary>
    private TimeSpan LifetimeFor(UserSession session)
    {
        var upstream = JsonSerializer.Deserialize<UpstreamTokens>(crypto.Decrypt(session.EncryptedUpstreamTokens))!;
        if (upstream.ExpiresAt is not { } expiry)
        {
            return DefaultLifetime;
        }

        var remaining = expiry - time.GetUtcNow();
        return remaining < MinimumLifetime ? DefaultLifetime
            : remaining > MaximumLifetime ? MaximumLifetime
            : remaining;
    }

    /// <summary>Runs the registered enrichers in a DI scope, then restores the protected claims.</summary>
    private async Task EnrichAsync(
        UserSession session, IReadOnlyList<string> scopes, TokenIssue reason, JsonObject merged, Dictionary<string, object> claims,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var enrichers = scope.ServiceProvider.GetServices<ITokenClaimsEnricher>().ToArray();
        if (enrichers.Length == 0)
        {
            return;
        }

        var protectedValues = claims.Where(c => TokenClaimsContext.Protected.Contains(c.Key)).ToArray();
        var context = new TokenClaimsContext(
            reason,
            session.Subject,
            session.ClientId,
            scopes,
            IdpClaims.Parse(session.IdTokenJson),
            IdpClaims.Parse(session.UserInfoJson),
            (JsonObject)merged.DeepClone(),
            IdpClaims.Parse(session.SessionDataJson) ?? new JsonObject(),
            claims);
        foreach (var enricher in enrichers)
        {
            await enricher.EnrichAsync(context, cancellationToken);
        }

        foreach (var name in TokenClaimsContext.Protected)
        {
            claims.Remove(name);
        }

        foreach (var (name, value) in protectedValues)
        {
            claims[name] = value;
        }
    }
}

/// <summary>A server access token and how long it is valid (its <c>expires_in</c>).</summary>
public sealed record IssuedAccessToken(string Token, TimeSpan Lifetime);
