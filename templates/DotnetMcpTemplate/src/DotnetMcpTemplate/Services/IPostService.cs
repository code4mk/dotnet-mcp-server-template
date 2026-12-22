using DotnetMcpTemplate.Models.Requests;
using DotnetMcpTemplate.Models.Responses;

namespace DotnetMcpTemplate.Services;

public interface IPostService
{
    Task<PagedResult<PostDto>> ListAsync(ListPostsRequest request, CancellationToken cancellationToken);

    /// <summary>Throws <c>AppException</c> (NotFound) when the post doesn't exist.</summary>
    Task<PostDto> GetAsync(int id, CancellationToken cancellationToken);
}
