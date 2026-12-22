using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace DotnetMcpTemplate.Models.Requests;

/// <summary>
/// Input of list_posts. Attributes describe the JSON schema the model sees AND are validated on every call.
///
/// <see cref="Validate"/> is the cross-field half: an attribute can only see one property, so a rule that
/// compares two of them has to live here. <c>IValidatableObject</c> runs only after every attribute has
/// passed, so it can assume <c>Page</c> and <c>PageSize</c> are each individually in range.
/// </summary>
public sealed record ListPostsRequest(
    [property: Range(1, 10), Description("Only posts owned by this user (1-10 in the sample API). Omit for all owners.")]
    int? OwnerUserId,

    [property: Range(1, 1000), Description("Page number, starting at 1.")]
    int Page = 1,

    [property: Range(1, 50), Description("Results per page (1-50).")]
    int PageSize = 10) : IValidatableObject
{
    /// <summary>How far past the start a request may begin. The sample API has no server-side paging.</summary>
    private const int MaxSkip = 500;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var skipped = (Page - 1) * PageSize;
        if (skipped > MaxSkip)
        {
            yield return new ValidationResult(
                $"Page {Page} at {PageSize} per page skips the first {skipped} posts, past the {MaxSkip} limit. Narrow the list with ownerUserId instead of paging this deep.",
                [nameof(Page), nameof(PageSize)]);
        }
    }
}
