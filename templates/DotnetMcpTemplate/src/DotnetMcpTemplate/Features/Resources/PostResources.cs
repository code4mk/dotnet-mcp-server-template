using System.ComponentModel;
using DotnetMcpTemplate.Core.Auth;
using DotnetMcpTemplate.Services;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Resources;

[McpServerResourceType]
[Authorize]
public sealed class PostResources(IPostService posts)
{
    /// <summary>
    /// The one place a scope policy is applied, so the template shows the mechanism on something a reader
    /// can call. Method-level, not class-level: a type can hold several resources at different levels.
    /// A caller without <c>posts:read</c> does not see this template in resources/templates/list and is
    /// refused if it reads the URI anyway — both halves are asserted in ResourceTests.
    /// </summary>
    [Authorize(Policy = Policies.PostsRead)]
    [McpServerResource(UriTemplate = "posts://{id}", Name = "post", Title = "Post", MimeType = "application/json")]
    [Description("A post's details by id.")]
    public async Task<TextResourceContents> GetPost(string id, CancellationToken cancellationToken) =>
        JsonResource.Create($"posts://{id}", await posts.GetAsync(ResourceArguments.PositiveInt(id, "id"), cancellationToken));
}
