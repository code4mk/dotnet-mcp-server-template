using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using ModelContextProtocol;

namespace DotnetMcpTemplate.Core.Mcp.Apps;

/// <summary>
/// Serves the MCP Apps built in mcp-app/. Suku writes one directory per entry plus suku-manifest.json; this
/// turns an entry into the single document a host loads into its sandboxed iframe, by replacing each asset
/// reference with the file's contents in the order the manifest records. Documents are cached, except in dev
/// so a rebuilt entry shows up without a restart.
/// </summary>
public sealed partial class UiBundles(string directory, SukuManifest? manifest, bool isDev)
{
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.Ordinal);

    public string Directory { get; } = directory;

    public SukuManifest? Manifest { get; } = manifest;

    public IEnumerable<KeyValuePair<string, SukuEntry>> Entries =>
        Manifest?.Entries ?? (IEnumerable<KeyValuePair<string, SukuEntry>>)[];

    public static UiBundles Load(McpAppsSettings settings, string contentRootPath, bool isDev)
    {
        var directory = Path.GetFullPath(Resolve(settings, contentRootPath));
        return new UiBundles(directory, SukuManifest.Load(directory), isDev);
    }

    /// <summary>One self-contained document for an entry, assets and all.</summary>
    public string Document(string entryId) => isDev ? Build(entryId) : _cache.GetOrAdd(entryId, Build);

    /// <summary>
    /// MCP_UI_DIR, else ui/ in the content root: the project folder under dotnet run / watch, so a rebuild
    /// is served without a restart; the app folder when published.
    /// </summary>
    private static string Resolve(McpAppsSettings settings, string contentRootPath) =>
        !string.IsNullOrWhiteSpace(settings.Directory)
            ? Path.GetFullPath(settings.Directory)
            : new[] { contentRootPath, AppContext.BaseDirectory }
                .Select(root => Path.Combine(root, "ui"))
                .FirstOrDefault(System.IO.Directory.Exists) ?? Path.Combine(AppContext.BaseDirectory, "ui");

    private string Build(string entryId)
    {
        var manifest = (isDev ? SukuManifest.Load(Directory) : Manifest)
            ?? throw new McpException($"No {SukuManifest.FileName} in {Directory}. Run `pnpm install && pnpm build` in mcp-app/.");

        var entry = manifest.Entry(entryId);
        var html = Read(entry.File);

        // Strategy A: the assets are served over HTTP and the document already points at them.
        if (!string.IsNullOrEmpty(manifest.AssetBaseUrl))
        {
            return html;
        }

        // Read every asset before emitting anything, so a missing file fails loudly instead of producing a
        // half-built document that renders blank with nothing in the console.
        var assets = entry.Assets.ToDictionary(asset => Name(asset.Path), asset => (asset.Type, Text: Read(asset.Path)), StringComparer.Ordinal);
        var used = new HashSet<string>(StringComparer.Ordinal);

        var document = AssetReference().Replace(html, match =>
        {
            var isLink = match.Groups["href"].Success;
            var url = isLink ? match.Groups["href"].Value : match.Groups["src"].Value;

            if (isLink && !Stylesheet().IsMatch(match.Value))
            {
                // A modulepreload points at a file that is about to be gone; anything else (icons, manifests)
                // is the application's own and stays.
                return ModulePreload().IsMatch(match.Value) ? string.Empty : match.Value;
            }

            if (!assets.TryGetValue(Name(url), out var asset))
            {
                return match.Value;
            }

            used.Add(Name(url));
            return asset.Type == SukuAssetType.Style
                ? $"<style>{EscapeStyle(asset.Text)}</style>"
                : $"<script type=\"module\">{EscapeScript(asset.Text)}</script>";
        });

        var unused = assets.Keys.Where(name => !used.Contains(name)).ToList();
        return unused.Count == 0
            ? document
            : throw new McpException(
                $"UI entry '{entryId}' lists {string.Join(", ", unused)} in the manifest, but its document never references them. Rebuild mcp-app/ rather than serving an incomplete document.");
    }

    /// <summary>Resolves a manifest path inside the build directory, refusing anything that escapes it.</summary>
    private string Read(string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(Directory, relativePath));
        if (!full.StartsWith(Directory + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new McpException($"Manifest path '{relativePath}' escapes {Directory}.");
        }

        return File.Exists(full)
            ? File.ReadAllText(full)
            : throw new McpException($"'{relativePath}' is in the manifest but missing from {Directory}. Rebuild mcp-app/.");
    }

    private static string Name(string path) => path.Split('/')[^1].Split('?')[0].Split('#')[0];

    /// <summary>
    /// A bundled string holding <c>&lt;/script&gt;</c> would end the inlined script, and <c>&lt;!--</c> would
    /// open a comment that swallows the rest. Both escapes parse in JavaScript as the original text.
    /// </summary>
    private static string EscapeScript(string code) =>
        ScriptEnd().Replace(code, @"<\/script").Replace("<!--", @"<\!--");

    /// <summary><c>&lt;/style&gt;</c> ends a style element the same way, and CSS has no escape for it.</summary>
    private static string EscapeStyle(string css) => StyleEnd().Replace(css, @"\3c /style");

    [GeneratedRegex("""<script\b[^>]*\bsrc=["'](?<src>[^"']+)["'][^>]*>\s*</script>|<link\b[^>]*\bhref=["'](?<href>[^"']+)["'][^>]*>""", RegexOptions.IgnoreCase)]
    private static partial Regex AssetReference();

    [GeneratedRegex("""\brel=["']?stylesheet""", RegexOptions.IgnoreCase)]
    private static partial Regex Stylesheet();

    [GeneratedRegex("""\brel=["']?modulepreload""", RegexOptions.IgnoreCase)]
    private static partial Regex ModulePreload();

    [GeneratedRegex("</script", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptEnd();

    [GeneratedRegex("</style", RegexOptions.IgnoreCase)]
    private static partial Regex StyleEnd();
}
