using System.Security.Claims;
using System.Text.Encodings.Web;
using DotnetMcpTemplate.Core.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DotnetMcpTemplate.IntegrationTests.TestInfrastructure;

/// <summary>
/// A bearer scheme that stands in for the OAuth proxy, so tests about tools, resources and prompts need no sign-in.
/// Token format: <c>Bearer test|{userId}|{space-separated scopes}</c>.
/// </summary>
public static class TestAuth
{
    public const string SchemeName = "Test";

    public static string Token(string userId, string scopes = "mcp:tools") => $"test|{userId}|{scopes}";

    /// <summary>Authenticates with <see cref="TestAuthHandler"/> instead of the tokens the OAuth proxy issues.</summary>
    public static void UseTestScheme(this IServiceCollection services)
    {
        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(SchemeName, _ => { });
        services.Configure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = SchemeName;
            options.DefaultAuthenticateScheme = SchemeName;
        });
    }
}

public sealed class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer test|", StringComparison.Ordinal))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var parts = header["Bearer ".Length..].Split('|');
        var claims = new List<Claim>
        {
            new(AppClaims.Subject, parts[1]),
            new(AppClaims.Name, "Test " + parts[1]),
            new(AppClaims.Scope, parts.Length > 2 ? parts[2] : string.Empty),
        };

        var identity = new ClaimsIdentity(claims, TestAuth.SchemeName, AppClaims.Name, ClaimTypes.Role);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), TestAuth.SchemeName)));
    }
}
