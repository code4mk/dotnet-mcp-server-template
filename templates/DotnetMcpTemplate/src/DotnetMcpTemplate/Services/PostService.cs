using DotnetMcpTemplate.Core.Common.Errors;
using DotnetMcpTemplate.Integrations.SampleApi;
using DotnetMcpTemplate.Models.Requests;
using DotnetMcpTemplate.Models.Responses;

namespace DotnetMcpTemplate.Services;

/// <summary>
/// Posts come from the sample HTTP API. Knows nothing about MCP; maps the external API's shapes to DTOs.
/// The sample API has no server-side paging, so the page is taken here.
/// </summary>
internal sealed class PostService(ISampleApiClient api) : IPostService
{
    public async Task<PagedResult<PostDto>> ListAsync(ListPostsRequest request, CancellationToken cancellationToken)
    {
        var posts = await api.GetPostsAsync(request.OwnerUserId, cancellationToken);
        return PagedResult<PostDto>.From(posts.OrderBy(post => post.Id).Select(ToDto), request.Page, request.PageSize);
    }

    public async Task<PostDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        var post = await api.GetPostAsync(id, cancellationToken)
            ?? throw AppException.NotFound("posts.not_found", $"Post {id} was not found.");
        return ToDto(post);
    }

    internal static PostDto ToDto(SamplePost post) => new(post.Id, post.UserId, post.Title, post.Body);
}
