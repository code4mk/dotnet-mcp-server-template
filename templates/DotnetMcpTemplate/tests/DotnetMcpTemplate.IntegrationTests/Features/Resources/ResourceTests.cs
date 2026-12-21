using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;
using ModelContextProtocol;
using McpAppsSdk = ModelContextProtocol.Extensions.Apps.McpApps;
using ModelContextProtocol.Protocol;

namespace DotnetMcpTemplate.IntegrationTests.Features.Resources;

[Collection(ServerCollection.Name)]
public sealed class ResourceTests(TestAuthServerFactory factory) : IClassFixture<TestAuthServerFactory>
{
    [Fact]
    public async Task Reads_a_templated_resource()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.ReadResourceAsync("users://1");

        var content = Assert.IsType<TextResourceContents>(Assert.Single(result.Contents));
        Assert.Equal("application/json", content.MimeType);
        Assert.Contains("Leanne", content.Text);
    }

    [Fact]
    public async Task Invalid_uri_values_are_rejected()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        await Assert.ThrowsAnyAsync<McpException>(async () => await client.ReadResourceAsync("users://abc"));
    }

    [Fact]
    public async Task Serves_an_mcp_app_as_one_document()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.ReadResourceAsync("ui://dotnetmcptemplate-slug/projects");

        var content = Assert.IsType<TextResourceContents>(Assert.Single(result.Contents));
        Assert.Equal(McpAppsSdk.HtmlMimeType, content.MimeType);
        Assert.Contains("<html", content.Text);

        // A host loads one document: every asset of the build is inlined, nothing is left to fetch.
        Assert.Contains("<script type=\"module\">", content.Text);
        Assert.DoesNotContain("<script type=\"module\" crossorigin src=", content.Text);
    }

    [Fact]
    public async Task Every_entry_of_the_build_is_a_resource()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var resources = await client.ListResourcesAsync();

        var ui = resources.Where(resource => resource.Uri.StartsWith("ui://", StringComparison.Ordinal)).Select(resource => resource.Uri);
        Assert.Equal(
            ["ui://dotnetmcptemplate-slug/projects", "ui://dotnetmcptemplate-slug/search", "ui://dotnetmcptemplate-slug/users"],
            ui.Order());
    }
}
