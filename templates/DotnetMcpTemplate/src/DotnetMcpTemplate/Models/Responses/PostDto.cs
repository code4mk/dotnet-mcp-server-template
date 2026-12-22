namespace DotnetMcpTemplate.Models.Responses;

/// <summary>A post from the sample API, mapped out of <c>SamplePost</c>.</summary>
public sealed record PostDto(int Id, int OwnerUserId, string Title, string Body);
