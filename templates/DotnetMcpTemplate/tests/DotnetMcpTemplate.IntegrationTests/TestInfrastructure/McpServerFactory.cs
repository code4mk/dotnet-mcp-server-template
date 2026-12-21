using System.Net.Http.Headers;
using DotnetMcpTemplate.Core.Auth.Oidc;
using DotnetMcpTemplate.Integrations.SampleApi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;

namespace DotnetMcpTemplate.IntegrationTests.TestInfrastructure;

/// <summary>
/// Starts the real server in memory, signing users in at <see cref="FakeIdentityProvider"/>. Settings go through
/// environment variables, like in production.
/// </summary>
public class McpServerFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Stands in for Redis, so the tests need no server: one store shared by every test server, the way instances and
    /// restarts share a real Redis.
    /// </summary>
    private static readonly IDistributedCache Store = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    public McpServerFactory() : this(new Dictionary<string, string?>())
    {
    }

    protected McpServerFactory(IDictionary<string, string?> overrides)
    {
        var settings = new Dictionary<string, string?>
        {
            ["APP_ENV"] = "dev",
            ["APP_URL"] = "http://localhost",
            ["MCP_PATH"] = "/mcp",
            ["AUTH_ENABLE"] = "true",   // set it on every server: environment variables outlive one factory
            ["OIDC_DISCOVERY_URL"] = FakeIdentityProvider.Issuer + "/.well-known/openid-configuration",
            ["OIDC_CLIENT_ID"] = FakeIdentityProvider.ClientId,
            ["OIDC_CLIENT_SECRET"] = FakeIdentityProvider.ClientSecret,
            ["OIDC_CLIENT_AUTH_METHOD"] = "client_secret_basic",
            ["OIDC_SCOPES"] = "openid,profile,email",
            ["OIDC_USERINFO"] = "true",
            ["AUTH_TOKEN_SIGNING_KEY"] = "integration-tests-signing-key-0123456789abcdef",
            ["SAMPLE_API_BASE_URL"] = "http://sample-api.test/",
        };
        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        foreach (var (key, value) in settings)
        {
            Environment.SetEnvironmentVariable(key, value);
        }

        _ = Server;   // start now, while these environment variables are set
    }

    public static FakeIdentityProvider Idp { get; } = new();

    public TestClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISampleApiClient>();
            services.AddSingleton<ISampleApiClient, FakeSampleApiClient>();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddHttpClient(OidcAuthSetup.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => Idp);

            services.RemoveAll<IDistributedCache>();
            services.AddSingleton(Store);
            services.Configure<HealthCheckServiceOptions>(options =>
            {
                if (options.Registrations.FirstOrDefault(registration => registration.Name == "redis") is { } redis)
                {
                    options.Registrations.Remove(redis);
                }
            });

            ConfigureTestServices(services);
        });
    }

    protected virtual void ConfigureTestServices(IServiceCollection services)
    {
    }

    /// <summary>An MCP client connected to /mcp. Pass a bearer token or null for anonymous.</summary>
    public async Task<McpClient> ConnectAsync(string? bearerToken)
    {
        var http = CreateClient();
        if (bearerToken is not null)
        {
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(http.BaseAddress!, "/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
            },
            http,
            ownsHttpClient: true);

        return await McpClient.CreateAsync(transport);
    }
}

/// <summary>The server with <see cref="TestAuth"/> tokens instead of a sign-in: for tools, resources and prompts.</summary>
public sealed class TestAuthServerFactory : McpServerFactory
{
    protected override void ConfigureTestServices(IServiceCollection services) => services.UseTestScheme();
}

/// <summary>The server with OIDC_USERINFO=false (the default): the identity comes from the ID token alone.</summary>
public sealed class IdTokenOnlyServerFactory()
    : McpServerFactory(new Dictionary<string, string?> { ["OIDC_USERINFO"] = "false" });

/// <summary>The server with AUTH_ENABLE=false: no sign-in, every request is the fixed developer user.</summary>
public sealed class AuthDisabledServerFactory()
    : McpServerFactory(new Dictionary<string, string?> { ["AUTH_ENABLE"] = "false" });
