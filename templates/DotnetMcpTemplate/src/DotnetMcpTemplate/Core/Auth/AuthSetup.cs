using DotnetMcpTemplate.Core.Auth.Dev;
using DotnetMcpTemplate.Core.Auth.Oidc;
using DotnetMcpTemplate.Core.Common.Settings;
using DotnetMcpTemplate.Core.Mcp;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModelContextProtocol.AspNetCore.Authentication;
using ModelContextProtocol.Authentication;

namespace DotnetMcpTemplate.Core.Auth;

public static class AuthSetup
{
    /// <summary>
    /// Registers authentication (AUTH_ENABLE), the MCP challenge and protected resource metadata, the policies and
    /// the injectable <see cref="AppUser"/>.
    /// </summary>
    public static IServiceCollection AddAppAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var app = configuration.ReadEnvSettings<AppSettings>();
        var auth = configuration.ReadEnvSettings<AuthSettings>();
        var mcp = configuration.ReadEnvSettings<McpSettings>();
        var resourceUrl = app.PublicUrl + mcp.NormalizedPath;

        services.AddHttpContextAccessor();
        services.AddScoped(sp => AppUser.FromPrincipal(sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.User));
        services.AddAppPolicies();
        services.AddCors(options => options.AddPolicy(OAuthCors.PolicyName, policy =>
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("WWW-Authenticate")));

        if (!auth.Enabled)
        {
            if (!app.IsDev)
            {
                throw new InvalidOperationException("AUTH_ENABLE=false is only allowed when APP_ENV=dev.");
            }

            services.AddAuthentication(DevAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevAuthenticationHandler>(DevAuthenticationHandler.SchemeName, _ => { });
            services.TryAddSingleton<IUpstreamTokenAccessor, NoUpstreamTokenAccessor>();
            return services;
        }

        var authentication = services.AddAuthentication();
        services.AddOidcAuth(configuration, authentication, app.PublicUrl, resourceUrl);

        services.Configure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = OidcAuthSetup.SchemeName;
            options.DefaultAuthenticateScheme = OidcAuthSetup.SchemeName;
            // The MCP scheme answers 401s with WWW-Authenticate: Bearer resource_metadata="...",
            // which tells MCP clients where to log in.
            options.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
        });

        authentication.AddMcp(options => options.ResourceMetadata = new ProtectedResourceMetadata
        {
            Resource = resourceUrl,
            AuthorizationServers = [app.PublicUrl],   // clients log in through this server
            ScopesSupported = AppScopes.All.ToList(),
            ResourceName = mcp.ServerName,
        });

        return services;
    }

    /// <summary>Maps the OAuth proxy endpoints (register, authorize, consent, callback, token, metadata).</summary>
    public static WebApplication MapAppAuth(this WebApplication app)
    {
        if (app.Services.GetRequiredService<AuthSettings>().Enabled)
        {
            OAuthProxyEndpoints.Map(app);
        }

        return app;
    }
}

public static class OAuthCors
{
    /// <summary>Public OAuth endpoints (metadata, register, token) are called from browser-based MCP clients.</summary>
    public const string PolicyName = "oauth-public";
}
