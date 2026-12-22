using System.ComponentModel;
using DotnetMcpTemplate.Core.Common.Errors;
using DotnetMcpTemplate.Services.Demo;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace DotnetMcpTemplate.Features.Resources;

/// <summary>
/// The resources behind search hits.
///
/// <b>[AllowAnonymous] is load-bearing.</b> It does not mean "no sign-in" — the MCP endpoint itself is behind
/// <c>RequireAuthorization()</c> (Core/Mcp/McpSetup.cs) — it means "no scope policy on top". <c>SearchTools</c>
/// carries the same attribute, so a user holding nothing but <c>mcp:tools</c> can run a search and get hits
/// back. Gate this resource behind a scope and every one of those hits points at something that caller cannot
/// read. A search result that cannot be opened is worse than no result, and authorization is just as good a
/// way to produce one as a wrong id.
///
/// It takes <see cref="DemoData"/> rather than a service because there is no business logic to put in
/// between — the demo workspace is already in memory. Compare <c>PostResources</c>, which goes through
/// <c>IPostService</c> because something has to own the HTTP call and the not-found mapping.
/// </summary>
[McpServerResourceType]
[AllowAnonymous]
public sealed class DemoResources(DemoData demo)
{
    [McpServerResource(UriTemplate = "demo://{id}", Name = "demo_item", Title = "Demo workspace item", MimeType = "application/json")]
    [Description("An item in the demo workspace by id. Search results point here.")]
    public TextResourceContents GetItem(string id)
    {
        // ValidationFilter covers tools and prompts, not resources (Core/Mcp/McpSetup.cs), so a value taken
        // out of the URI is checked by hand.
        var number = ResourceArguments.PositiveInt(id, "id");
        var item = demo.Find(number)
            ?? throw AppException.NotFound("demo.not_found", $"Demo item {number} was not found.");

        return JsonResource.Create($"demo://{number}", item);
    }
}
