using System.ComponentModel;
using DotnetMcpTemplate.Models.Requests;
using DotnetMcpTemplate.Models.Responses;
using DotnetMcpTemplate.Services;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Extensions.Apps;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Tools;

/// <summary>The other half of the sample HTTP API, alongside <see cref="UserTools"/>.</summary>
[McpServerToolType]
[Authorize]
public sealed class PostTools(IPostService posts)
{
    /// <summary>MCP App: clients that support MCP Apps render the posts entry with this tool's result.</summary>
    [McpServerTool(Name = "list_posts", Title = "List posts", ReadOnly = true, Destructive = false, Idempotent = true, UseStructuredContent = true)]
    [McpAppUi(ResourceUri = "ui://mcp-app/posts")]
    [Description("Lists posts, optionally for one owner, one page at a time. Each one is readable at posts://{id}.")]
    public Task<PagedResult<PostDto>> ListPosts(ListPostsRequest request, CancellationToken cancellationToken) =>
        posts.ListAsync(request, cancellationToken);
}
