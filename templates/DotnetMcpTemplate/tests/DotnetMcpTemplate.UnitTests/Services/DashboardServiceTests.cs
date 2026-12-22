using DotnetMcpTemplate.Services;
using DotnetMcpTemplate.Services.Demo;

namespace DotnetMcpTemplate.UnitTests.Services;

/// <summary>
/// No fake, no mock, no setup. A service with no external dependency needs none of that, which is half
/// the reason the template keeps one of each kind.
///
/// The sequences below are spelled out in full rather than checked for a property like "descending".
/// DemoData's natural grouping order is 3, 2, 2, 4, 1 by owner, so an implementation that forgot to sort
/// would produce a visibly different list — which is the point. An earlier version of these tests asserted
/// only that the output was descending, and passed with the sort deleted.
/// </summary>
public sealed class DashboardServiceTests
{
    private readonly DashboardService _service = new(new DemoData());

    [Fact]
    public async Task Counts_every_item_in_the_workspace()
    {
        var summary = await _service.GetSummaryAsync(CancellationToken.None);

        Assert.Equal(12, summary.TotalItems);
        Assert.Equal(5, summary.Owners);
        Assert.Equal(12, summary.ByOwner.Sum(owner => owner.Items));
        Assert.Equal(12, summary.ByStatus.Sum(status => status.Items));
    }

    [Fact]
    public async Task Orders_owners_by_count_then_by_id()
    {
        var summary = await _service.GetSummaryAsync(CancellationToken.None);

        // Owner 5 is last in the data and first here; owners 2 and 3 are tied on two items each and owner 3
        // comes first in the data, so the id tie-break is what puts 2 ahead of 3.
        Assert.Equal(
            [(5, 4), (1, 3), (2, 2), (3, 2), (4, 1)],
            summary.ByOwner.Select(owner => (owner.OwnerUserId, owner.Items)));

        Assert.Equal(
            ["Noor Abadi", "Ren Okafor", "Kai Lindgren", "Wren Castellan", "Ira Halvorsen"],
            summary.ByOwner.Select(owner => owner.OwnerName));
    }

    [Fact]
    public async Task Orders_statuses_by_count_then_by_name()
    {
        var summary = await _service.GetSummaryAsync(CancellationToken.None);

        // "active" and "paused" are tied on three each, and "paused" appears first in the data, so the
        // ordinal tie-break is what puts "active" ahead of it.
        Assert.Equal(
            [("done", 6), ("active", 3), ("paused", 3)],
            summary.ByStatus.Select(status => (status.Status, status.Items)));
    }
}
