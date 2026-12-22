using Microsoft.AspNetCore.Authorization;

namespace DotnetMcpTemplate.Core.Auth;

/// <summary>
/// Authorization policy names. Use them on tools, resources and prompts:
/// <c>[Authorize(Policy = Policies.PostsRead)]</c>. Plain <c>[Authorize]</c> means "any signed-in user".
/// </summary>
public static class Policies
{
    /// <summary>Requires the <c>posts:read</c> scope.</summary>
    public const string PostsRead = AppScopes.PostsRead;

    internal static IServiceCollection AddAppPolicies(this IServiceCollection services)
    {
        services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>();

        services.AddAuthorizationBuilder()
            .AddPolicy(PostsRead, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new ScopeRequirement(AppScopes.PostsRead)));

        // Policies on IdP claims (roles, groups, tenant, ...): put the claim in the token with an
        // ITokenClaimsEnricher (docs/development/users-and-claims.md), then e.g.
        //   .AddPolicy("admin", policy => policy.RequireAuthenticatedUser().RequireClaim("roles", "admin"))
        // IdPs name and shape these claims differently, so the template doesn't assume one.

        return services;
    }
}
