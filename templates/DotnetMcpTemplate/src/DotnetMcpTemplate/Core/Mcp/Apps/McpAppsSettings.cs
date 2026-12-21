using DotnetMcpTemplate.Core.Common.Settings;

namespace DotnetMcpTemplate.Core.Mcp.Apps;

public sealed class McpAppsSettings : IEnvSettings
{
    /// <summary>The MCP Apps build (suku-manifest.json and its entries). Empty = ui/ next to the app.</summary>
    [ConfigurationKeyName("MCP_UI_DIR")]
    public string? Directory { get; init; }
}
