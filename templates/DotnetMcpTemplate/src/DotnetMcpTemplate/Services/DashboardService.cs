using DotnetMcpTemplate.Models.Responses;
using DotnetMcpTemplate.Services.Demo;

namespace DotnetMcpTemplate.Services;

/// <summary>
/// Counts the demo workspace by owner and by status. No I/O at all: the async signature is here because the
/// interface a real implementation would need is async, not because this one waits for anything.
/// </summary>
internal sealed class DashboardService(DemoData demo) : IDashboardService
{
    public Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var byOwner = demo.Items
            .GroupBy(item => (item.OwnerUserId, item.OwnerName))
            .Select(group => new OwnerItemCount(group.Key.OwnerUserId, group.Key.OwnerName, group.Count()))
            .OrderByDescending(owner => owner.Items)
            .ThenBy(owner => owner.OwnerUserId)
            .ToList();

        var byStatus = demo.Items
            .GroupBy(item => item.Status)
            .Select(group => new StatusCount(group.Key, group.Count()))
            .OrderByDescending(status => status.Items)
            .ThenBy(status => status.Status, StringComparer.Ordinal)
            .ToList();

        return Task.FromResult(new DashboardSummary(demo.Items.Count, byOwner.Count, byOwner, byStatus));
    }
}
