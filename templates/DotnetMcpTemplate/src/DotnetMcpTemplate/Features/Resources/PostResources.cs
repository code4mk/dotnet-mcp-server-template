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
    /// Method-level, not class-level: a type can hold several resources at different levels.
    ///
    /// Everything that hands back post content carries this same policy — this resource, the list_posts
    /// tool and the post_status_report prompt. Scope a feature, not a file: gating one of the three while
    /// the others return the same fields would protect nothing.
    /// A caller without <c>posts:read</c> does not see this template in resources/templates/list and is
    /// refused if it reads the URI anyway — both halves are asserted in ResourceTests.
    /// </summary>
    [Authorize(Policy = Policies.PostsRead)]
    [McpServerResource(UriTemplate = "posts://{id}", Name = "post", Title = "Post", MimeType = "application/json")]
    [Description("A post's details by id.")]
    public async Task<TextResourceContents> GetPost(string id, CancellationToken cancellationToken) =>
        JsonResource.Create($"posts://{id}", await posts.GetAsync(ResourceArguments.PositiveInt(id, "id"), cancellationToken));
}
