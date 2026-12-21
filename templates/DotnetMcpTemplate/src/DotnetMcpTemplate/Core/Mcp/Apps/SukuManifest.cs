using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotnetMcpTemplate.Core.Mcp.Apps;

/// <summary>
/// suku-manifest.json, written by <c>pnpm build</c> in mcp-app/: one entry per tool UI, each with the resource
/// URI to register and its assets in load order. Paths are relative to the directory holding the manifest.
/// </summary>
public sealed record SukuManifest(
    int Version,
    string App,
    string? AssetBaseUrl,
    IReadOnlyDictionary<string, SukuEntry> Entries)
{
    public const int SupportedVersion = 1;

    public const string FileName = "suku-manifest.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Reads the manifest, or null when the UI has not been built.</summary>
    public static SukuManifest? Load(string directory)
    {
        var path = Path.Combine(directory, FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        var manifest = JsonSerializer.Deserialize<SukuManifest>(File.ReadAllText(path), Json)
            ?? throw new InvalidOperationException($"{path} is empty.");

        // Checked on read, not on use: a server that cannot serve its UI should say so at boot, not in front
        // of a user on the first tool call.
        return manifest.Version == SupportedVersion
            ? manifest
            : throw new InvalidOperationException(
                $"{path}: manifest version {manifest.Version} is not supported; this server reads version {SupportedVersion}.");
    }

    public SukuEntry Entry(string entryId) =>
        Entries.TryGetValue(entryId, out var entry)
            ? entry
            : throw new InvalidOperationException(
                $"No UI entry '{entryId}' in the manifest. Known entries: {string.Join(", ", Entries.Keys)}.");
}

public sealed record SukuEntry(string Dir, string File, string ResourceUri, IReadOnlyList<SukuAsset> Assets);

public sealed record SukuAsset(string Path, SukuAssetType Type);

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SukuAssetType
{
    Script,
    Style,
    Asset,
}
