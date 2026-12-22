using System.ComponentModel;
using DotnetMcpTemplate.Models.Requests;
using DotnetMcpTemplate.Models.Responses;
using DotnetMcpTemplate.Services;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Extensions.Apps;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Tools;

/// <summary>Tools are thin: declare the MCP shape, take validated input, call one service method.</summary>
[McpServerToolType]
[Authorize]
public sealed class UserTools(IUserService users)
{
    /// <summary>MCP App: clients that support MCP Apps render the users entry with this tool's result.</summary>
    [McpServerTool(Name = "list_users", Title = "List users", ReadOnly = true, Destructive = false, Idempotent = true, UseStructuredContent = true)]
    [McpAppUi(ResourceUri = "ui://mcp-app/users")]
    [Description("Lists users, optionally filtered by name, username or email, one page at a time.")]
    public Task<PagedResult<UserDto>> ListUsers(ListUsersRequest request, CancellationToken cancellationToken) =>
        users.ListAsync(request, cancellationToken);
}
