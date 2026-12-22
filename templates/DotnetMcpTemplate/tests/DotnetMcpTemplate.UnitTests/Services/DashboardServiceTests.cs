using DotnetMcpTemplate.Services;
using DotnetMcpTemplate.Services.Demo;

namespace DotnetMcpTemplate.UnitTests.Services;

/// <summary>
/// No fake, no mock, no setup. A service with no external dependency needs none of that, which is half
/// the reason the template keeps one of each kind.
/// </summary>
public sealed class DashboardServiceTests
{
    private readonly DashboardService _service = new(new DemoData());

    [Fact]
    public async Task Counts_every_item_in_the_workspace()
    {
        var summary = await _service.GetSummaryAsync(CancellationToken.None);

        Assert.Equal(new DemoData().Items.Count, summary.TotalItems);
        Assert.Equal(summary.ByOwner.Sum(owner => owner.Items), summary.TotalItems);
        Assert.Equal(summary.ByStatus.Sum(status => status.Items), summary.TotalItems);
    }

    [Fact]
    public async Task Groups_by_owner_largest_first()
    {
        var summary = await _service.GetSummaryAsync(CancellationToken.None);

        Assert.Equal(summary.ByOwner.Count, summary.Owners);
        Assert.Equal(summary.ByOwner.OrderByDescending(owner => owner.Items).Select(owner => owner.Items), summary.ByOwner.Select(owner => owner.Items));
        Assert.All(summary.ByOwner, owner => Assert.False(string.IsNullOrWhiteSpace(owner.OwnerName)));
    }

    [Fact]
    public async Task Groups_by_status()
    {
        var summary = await _service.GetSummaryAsync(CancellationToken.None);

        Assert.Contains(summary.ByStatus, status => status.Status == "active");
        Assert.Equal(summary.ByStatus.Select(status => status.Status).Distinct().Count(), summary.ByStatus.Count);
    }
}
