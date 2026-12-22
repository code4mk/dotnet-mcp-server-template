using DotnetMcpTemplate.Services;
using DotnetMcpTemplate.Services.Demo;

namespace DotnetMcpTemplate.UnitTests.Services;

public sealed class SearchServiceTests
{
    private readonly SearchService _service = new(new DemoData());

    [Fact]
    public async Task Matches_titles_and_summaries_case_insensitively()
    {
        var hits = await _service.SearchAsync("CACHE", 5, CancellationToken.None);

        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Contains("cache", hit.Title + hit.Snippet, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Every_hit_points_at_a_readable_resource()
    {
        var hits = await _service.SearchAsync("e", 20, CancellationToken.None);

        // demo:// and not posts://: the hits come from the demo workspace, and DemoResources serves it to
        // the same anonymous audience that can run the search.
        Assert.All(hits, hit => Assert.StartsWith("demo://", hit.Uri, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Honours_the_limit()
    {
        var hits = await _service.SearchAsync("e", 2, CancellationToken.None);

        Assert.Equal(2, hits.Count);
    }

    [Fact]
    public async Task No_match_is_an_empty_list_not_an_error()
    {
        var hits = await _service.SearchAsync("zzzzzz", 5, CancellationToken.None);

        Assert.Empty(hits);
    }
}
