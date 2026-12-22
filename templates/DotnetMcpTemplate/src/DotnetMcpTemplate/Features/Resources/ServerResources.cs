using System.ComponentModel;
using DotnetMcpTemplate.Core.Mcp;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Resources;

/// <summary>A direct (non-template) public resource.</summary>
[McpServerResourceType]
[AllowAnonymous]
public sealed class ServerResources(McpSettings settings)
{
    [McpServerResource(UriTemplate = "info://server", Name = "server_info", Title = "About this server", MimeType = "text/markdown")]
    [Description("What this MCP server offers and how to use it.")]
    public string GetServerInfo() => $"""
        # {settings.ServerName} {AppVersion.Current}

        - Tools: `search` (public), `whoami`, `list_users`, `show_dashboard`, `list_posts` (needs `posts:read`).
        - Resources: `users://{"{id}"}`, `posts://{"{id}"}` (needs `posts:read`), `demo://{"{id}"}` (public),
          `ui://mcp-app/users`, `ui://mcp-app/posts`, `ui://mcp-app/dashboard`, `ui://mcp-app/search`.
        - Prompts: `search_help`, `summarize_user`, `post_status_report` (needs `posts:read`).
        """;
}
