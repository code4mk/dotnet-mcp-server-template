using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using DotnetMcpTemplate.Core.Auth;
using DotnetMcpTemplate.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Prompts;

[McpServerPromptType]
[Authorize]
public sealed class PostPrompts(IPostService posts)
{
    // Serialises the whole post into the prompt, so it needs the same scope the post resource needs.
    [Authorize(Policy = Policies.PostsRead)]
    [McpServerPrompt(Name = "post_status_report", Title = "Post status report")]
    [Description("Drafts a status report about a post, written for the chosen audience.")]
    public async Task<IEnumerable<ChatMessage>> StatusReport(
        [Range(1, int.MaxValue), Description("The post id.")] int postId,
        [AllowedValues("team", "executives"), Description("team (detailed) or executives (short).")] string audience = "team",
        CancellationToken cancellationToken = default)
    {
        var post = await posts.GetAsync(postId, cancellationToken);
        var style = audience == "executives"
            ? "Keep it to 5 lines: status, key risk, next milestone, decision needed."
            : "Include progress, risks with owners, next steps and open questions.";

        return
        [
            new(ChatRole.User, $"Write a status report about this post. {style}"),
            new(ChatRole.User, JsonSerializer.Serialize(post)),
        ];
    }
}
