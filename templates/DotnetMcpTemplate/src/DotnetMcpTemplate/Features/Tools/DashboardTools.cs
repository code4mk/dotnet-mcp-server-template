using System.ComponentModel;
using DotnetMcpTemplate.Models.Responses;
using DotnetMcpTemplate.Services;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Extensions.Apps;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Tools;

/// <summary>Reads the in-memory demo workspace: a tool with no external dependency, unlike the two above.</summary>
[McpServerToolType]
[Authorize]
public sealed class DashboardTools(IDashboardService dashboard)
{
    /// <summary>MCP App: clients that support MCP Apps render the dashboard entry with this tool's result.</summary>
    [McpServerTool(Name = "show_dashboard", Title = "Workspace dashboard", ReadOnly = true, Destructive = false, Idempotent = true, UseStructuredContent = true)]
    [McpAppUi(ResourceUri = "ui://mcp-app/dashboard")]
    [Description("Shows an interactive dashboard of the demo workspace by owner and status. Also returns the numbers as data.")]
    public Task<DashboardSummary> ShowDashboard(CancellationToken cancellationToken) =>
        dashboard.GetSummaryAsync(cancellationToken);
}
