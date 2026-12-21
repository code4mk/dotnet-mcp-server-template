using System.Text.Json.Nodes;
using ModelContextProtocol.Server;
using McpAppsSdk = ModelContextProtocol.Extensions.Apps.McpApps;

namespace DotnetMcpTemplate.Core.Mcp.Apps;

/// <summary>
/// One MCP resource per built UI entry, at the URI the manifest gives it. A tool opens one by naming the same
/// URI in <c>[McpAppUi]</c>. The HTML holds no data of its own; the tool's result is what the host passes in.
/// </summary>
public static class UiAppResources
{
    public static IEnumerable<McpServerResource> From(UiBundles bundles) =>
        bundles.Entries.Select(entry => McpServerResource.Create(
            () => bundles.Document(entry.Key),
            new McpServerResourceCreateOptions
            {
                UriTemplate = entry.Value.ResourceUri,
                Name = $"{entry.Key.Replace('-', '_')}_ui",
                Title = entry.Key,
                Description = $"MCP App: {entry.Key}.",
                MimeType = McpAppsSdk.HtmlMimeType,
                Meta = new JsonObject { ["ui"] = new JsonObject { ["prefersBorder"] = true } },
            }));
}
