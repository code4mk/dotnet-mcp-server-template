using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using DotnetMcpTemplate.Models.Responses;
using DotnetMcpTemplate.Services;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Extensions.Apps;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Tools;

/// <summary>Public tools: open to every signed-in user, no scope needed.</summary>
[McpServerToolType]
[AllowAnonymous]
public sealed class SearchTools(ISearchService search)
{
    [McpServerTool(Name = "search", Title = "Search projects", ReadOnly = true, Destructive = false, Idempotent = true, UseStructuredContent = true)]
    [McpAppUi(ResourceUri = "ui://dotnetmcptemplate-slug/search")]
    [Description("Searches public projects by text. Each result has a resource URI you can read for details.")]
    public async Task<SearchResults> Search(
        [Required, StringLength(100, MinimumLength = 2), Description("Words to search for.")] string query,
        [Range(1, 20), Description("Maximum number of results (1-20).")] int limit = 5,
        CancellationToken cancellationToken = default) =>
        new(query, await search.SearchAsync(query, limit, cancellationToken));
}
