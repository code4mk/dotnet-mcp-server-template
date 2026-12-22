using DotnetMcpTemplate.Core.Common.Settings;
using DotnetMcpTemplate.Core.Redis;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace DotnetMcpTemplate.Core.Auth.Oidc;

/// <summary>
/// The OAuth proxy, which works with every OIDC identity provider, including ones without dynamic client
/// registration. MCP clients register with and log in through this server; the server logs the user in at your IdP
/// with your client id, validates the ID token, merges userinfo and issues its own token.
/// </summary>
public static class OidcAuthSetup
{
    public const string SchemeName = "McpServerToken";
    public const string HttpClientName = "oidc-upstream";

    /// <summary>Registers the proxy and the scheme that validates the tokens it issues.</summary>
    public static void AddOidcAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        AuthenticationBuilder authentication,
        string publicUrl,
        string resourceUrl)
    {
        services.AddEnvSettings<OidcSettings>(configuration);
        services.AddEnvSettings<OidcProxySettings>(configuration);

        // Sign-ins live in Redis, so they survive restarts and are shared by every instance: the app's shared
        // connection, the REDIS_* settings by default or your IRedisConnectionFactory.
        services.AddAppRedis(configuration);
        services.AddStackExchangeRedisCache(options => options.InstanceName = "mcp-auth:");
        services.AddOptions<RedisCacheOptions>()
            .Configure<RedisConnection>((options, redis) => options.ConnectionMultiplexerFactory = redis.GetAsync);

        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30));
        services.AddSingleton<AuthCrypto>();
        services.AddSingleton<AuthStore>();
        services.AddSingleton<OidcDiscovery>();
        services.AddSingleton<UpstreamIdpClient>();
        services.AddSingleton<RedirectUriPolicy>();
        services.AddSingleton<ClaimsMerger>();
        services.AddSingleton<TokenIssuer>();
        services.AddSingleton<OAuthProxy>();
        services.AddSingleton<IUpstreamTokenAccessor, OidcUpstreamTokenAccessor>();

        // Validates the tokens this server issues (HS256, issuer = APP_URL, audience = MCP URL).
        authentication.AddJwtBearer(SchemeName, _ => { });
        services.AddOptions<JwtBearerOptions>(SchemeName)
            .Configure<AuthCrypto>((options, crypto) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = publicUrl,
                    ValidateAudience = true,
                    ValidAudience = resourceUrl,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = crypto.AccessTokenKey,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = AppClaims.Name,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });
    }
}
