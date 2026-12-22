using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace DotnetMcpTemplate.Models.Requests;

/// <summary>Input of list_users. Attributes describe the JSON schema the model sees AND are validated on every call.</summary>
public sealed record ListUsersRequest(
    [property: StringLength(100), Description("Text to find in the user's name, username or email. Omit to list everyone.")]
    string Query = "",

    [property: Range(1, 1000), Description("Page number, starting at 1.")]
    int Page = 1,

    [property: Range(1, 50), Description("Results per page (1-50).")]
    int PageSize = 10);
