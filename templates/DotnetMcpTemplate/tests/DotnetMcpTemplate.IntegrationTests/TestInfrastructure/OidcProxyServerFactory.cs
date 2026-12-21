using DotnetMcpTemplate.Core.Auth.Oidc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DotnetMcpTemplate.IntegrationTests.TestInfrastructure;

/// <summary>The server with the default oidc provider, talking to <see cref="FakeIdentityProvider"/>.</summary>
public class OidcProxyServerFactory : McpServerFactory
{
    /// <summary>
    /// Stands in for Redis, so the tests need no server: one store shared by every test server, the way instances and
    /// restarts share a real Redis.
    /// </summary>
    private static readonly IDistributedCache Store = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    public OidcProxyServerFactory() : base(Settings())
    {
    }

    public static FakeIdentityProvider Idp { get; } = new();

    public TestClock Clock { get; } = new();

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(Clock);
        services.RemoveAll<IDistributedCache>();
        services.AddSingleton(Store);
        services.AddHttpClient(OidcAuthProvider.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => Idp);
    }

    private static Dictionary<string, string?> Settings() => new()
    {
        ["AUTH_PROVIDER"] = "oidc",
        ["OIDC_DISCOVERY_URL"] = FakeIdentityProvider.Issuer + "/.well-known/openid-configuration",
        ["OIDC_CLIENT_ID"] = FakeIdentityProvider.ClientId,
        ["OIDC_CLIENT_SECRET"] = FakeIdentityProvider.ClientSecret,
        ["OIDC_CLIENT_AUTH_METHOD"] = "client_secret_basic",
        ["OIDC_SCOPES"] = "openid,profile,email",
        ["OIDC_USERINFO"] = "auto",
        ["OIDC_TOKEN_CLAIMS"] = "department,roles",
        ["AUTH_TOKEN_SIGNING_KEY"] = "integration-tests-signing-key-0123456789abcdef",
        ["AUTH_REFRESH_REUSE_SECONDS"] = "30",
    };
}
