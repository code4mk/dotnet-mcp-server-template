namespace DotnetMcpTemplate.Models.Responses;

/// <summary>Data behind the dashboard (MCP App). Returned as structured content.</summary>
public sealed record DashboardSummary(
    int TotalItems,
    int Owners,
    IReadOnlyList<OwnerItemCount> ByOwner,
    IReadOnlyList<StatusCount> ByStatus);

public sealed record OwnerItemCount(int OwnerUserId, string OwnerName, int Items);

public sealed record StatusCount(string Status, int Items);
