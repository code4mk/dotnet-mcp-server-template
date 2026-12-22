using DotnetMcpTemplate.Models.Responses;
using DotnetMcpTemplate.Services.Demo;

namespace DotnetMcpTemplate.Services;

/// <summary>
/// Public search across the demo workspace. Results point at <c>demo://{id}</c>, which
/// <c>DemoResources</c> serves anonymously — the same audience that can run the search.
/// </summary>
internal sealed class SearchService(DemoData demo) : ISearchService
{
    public Task<IReadOnlyList<SearchResultDto>> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        var term = query.Trim();

        IReadOnlyList<SearchResultDto> hits = demo.Items
            .Where(item => item.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.Summary.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Take(limit)
            .Select(item => new SearchResultDto("item", item.Title, Snippet(item.Summary), $"demo://{item.Id}"))
            .ToList();

        return Task.FromResult(hits);
    }

    private static string Snippet(string text)
    {
        var line = text.ReplaceLineEndings(" ");
        return line.Length > 140 ? line[..140] + "…" : line;
    }
}
