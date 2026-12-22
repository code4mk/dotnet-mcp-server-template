using System.Text.Json;
using DotnetMcpTemplate.Core.Mcp.Apps;
using ModelContextProtocol;

namespace DotnetMcpTemplate.UnitTests.Core.Mcp;

/// <summary>
/// Turning a suku build into one document. The failures here are the ones that render a blank panel with
/// nothing in the console, so each is a test rather than a comment.
/// </summary>
public sealed class UiBundlesTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("suku-build").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Assets_are_inlined_in_the_order_the_manifest_gives()
    {
        Build(script: "console.log(1);", style: "body { color: red }");

        var document = Load().Document("projects");

        Assert.Contains("<style>body { color: red }</style>", document);
        Assert.Contains("<script type=\"module\">console.log(1);</script>", document);
        Assert.DoesNotContain("assets/index.js", document);
        Assert.DoesNotContain("modulepreload", document);
    }

    [Fact]
    public void A_closing_tag_inside_an_asset_cannot_end_the_element()
    {
        Build(script: """const html = "</script><!--";""", style: "/* </style> */");

        var document = Load().Document("projects");

        Assert.Contains(@"<\/script>", document);
        Assert.Contains(@"<\!--", document);
        Assert.Contains(@"\3c /style", document);
        Assert.Equal(1, Occurrences(document, "</script>"));
        Assert.Equal(1, Occurrences(document, "</style>"));
    }

    [Fact]
    public void An_asset_missing_from_the_build_is_refused()
    {
        Build(script: "console.log(1);", style: "body {}");
        File.Delete(Path.Combine(_dir, "apps/projects/assets/index.css"));

        var error = Assert.Throws<McpException>(() => Load().Document("projects"));

        Assert.Contains("index.css", error.Message);
    }

    [Fact]
    public void An_asset_the_document_never_references_is_refused()
    {
        Build(script: "console.log(1);", style: "body {}");
        File.WriteAllText(Path.Combine(_dir, "apps/projects/index.html"), "<html><body></body></html>");

        var error = Assert.Throws<McpException>(() => Load().Document("projects"));

        Assert.Contains("Rebuild", error.Message);
    }

    [Fact]
    public void A_path_that_escapes_the_build_directory_is_refused()
    {
        Build(script: "console.log(1);", style: "body {}", scriptPath: "../../../secrets.js");

        var error = Assert.Throws<McpException>(() => Load().Document("projects"));

        Assert.Contains("escapes", error.Message);
    }

    [Fact]
    public void A_manifest_version_this_server_cannot_read_is_refused()
    {
        Build(script: "console.log(1);", style: "body {}", version: 2);

        var error = Assert.Throws<InvalidOperationException>(() => SukuManifest.Load(_dir));

        Assert.Contains("version 2", error.Message);
    }

    [Fact]
    public void A_directory_without_a_manifest_has_no_entries()
    {
        var bundles = Load();

        Assert.Null(bundles.Manifest);
        Assert.Empty(bundles.Entries);
    }

    private UiBundles Load() => UiBundles.Load(new McpAppsSettings { Directory = _dir }, _dir, isDev: false);

    private void Build(string script, string style, string? scriptPath = null, int version = 1)
    {
        Directory.CreateDirectory(Path.Combine(_dir, "apps/projects/assets"));
        File.WriteAllText(Path.Combine(_dir, "apps/projects/assets/index.js"), script);
        File.WriteAllText(Path.Combine(_dir, "apps/projects/assets/index.css"), style);
        File.WriteAllText(
            Path.Combine(_dir, "apps/projects/index.html"),
            """
            <!DOCTYPE html><html><head>
            <link rel="modulepreload" href="./assets/index.js">
            <script type="module" crossorigin src="./assets/index.js"></script>
            <link rel="stylesheet" href="./assets/index.css">
            </head><body><div id="root"></div></body></html>
            """);

        var manifest = new
        {
            version,
            app = "test-app",
            format = "independent",
            assetBaseUrl = (string?)null,
            entries = new
            {
                projects = new
                {
                    dir = "apps/projects",
                    file = "apps/projects/index.html",
                    resourceUri = "ui://test-app/projects",
                    assets = new[]
                    {
                        new { path = scriptPath ?? "apps/projects/assets/index.js", type = "script" },
                        new { path = "apps/projects/assets/index.css", type = "style" },
                    },
                },
            },
        };

        File.WriteAllText(Path.Combine(_dir, SukuManifest.FileName), JsonSerializer.Serialize(manifest));
    }

    private static int Occurrences(string text, string value) =>
        text.Split(value, StringSplitOptions.None).Length - 1;
}
