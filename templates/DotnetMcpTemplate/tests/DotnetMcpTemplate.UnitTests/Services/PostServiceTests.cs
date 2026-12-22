using DotnetMcpTemplate.Core.Common.Errors;
using DotnetMcpTemplate.Models.Requests;
using DotnetMcpTemplate.Services;
using DotnetMcpTemplate.UnitTests.Fakes;

namespace DotnetMcpTemplate.UnitTests.Services;

/// <summary>A service over the sample HTTP API: it needs a fake client. Compare the two below, which do not.</summary>
public sealed class PostServiceTests
{
    private readonly FakeSampleApiClient _api = new();
    private readonly PostService _service;

    public PostServiceTests() => _service = new PostService(_api);

    [Fact]
    public async Task Lists_every_post_when_no_owner_is_given()
    {
        var page = await _service.ListAsync(new ListPostsRequest(null), CancellationToken.None);

        Assert.Equal(6, page.TotalCount);
        Assert.Equal(6, page.Items.Count);
    }

    [Fact]
    public async Task Sorts_by_id_whatever_order_the_api_returns()
    {
        // The fake hands back 3, 1, 6, 2, 4, 5. Paging a list in the API's order would make page 2 depend on
        // how the upstream rows happened to come out.
        var page = await _service.ListAsync(new ListPostsRequest(null, PageSize: 50), CancellationToken.None);

        Assert.Equal([1, 2, 3, 4, 5, 6], page.Items.Select(post => post.Id));
    }

    [Fact]
    public async Task Filters_by_owner()
    {
        var page = await _service.ListAsync(new ListPostsRequest(OwnerUserId: 1), CancellationToken.None);

        Assert.Equal(3, page.TotalCount);
        Assert.All(page.Items, post => Assert.Equal(1, post.OwnerUserId));
        Assert.Equal([1, 2, 3], page.Items.Select(post => post.Id));
    }

    [Fact]
    public async Task Pages_the_results()
    {
        var page = await _service.ListAsync(new ListPostsRequest(null, Page: 2, PageSize: 4), CancellationToken.None);

        Assert.Equal(6, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(5, page.Items[0].Id);
        Assert.False(page.HasNextPage);
    }

    [Fact]
    public async Task Get_unknown_post_is_not_found()
    {
        var exception = await Assert.ThrowsAsync<AppException>(() => _service.GetAsync(404, CancellationToken.None));

        Assert.Equal(AppErrorKind.NotFound, exception.Kind);
        Assert.Equal("posts.not_found", exception.Code);
    }
}
