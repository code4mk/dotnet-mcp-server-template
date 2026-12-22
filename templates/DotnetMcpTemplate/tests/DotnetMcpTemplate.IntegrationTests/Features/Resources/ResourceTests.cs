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
    public async Task Business_errors_reach_the_caller()
    {
        // Every tool is read-only now and an empty page is not an error, so the place a business error
        // still surfaces is a resource asked for an id that does not exist.
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools posts:read"));

        var exception = await Assert.ThrowsAnyAsync<McpException>(async () => await client.ReadResourceAsync("posts://999"));
        Assert.Contains("not found", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_search_hit_is_readable_by_whoever_can_search()
    {
        // SearchTools needs no scope, so its hits must be readable with no scope either. Both carry
        // [AllowAnonymous], which means "no policy on top of the endpoint's sign-in requirement".
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools"));
        var result = await client.ReadResourceAsync("demo://4");

        var content = Assert.IsType<TextResourceContents>(Assert.Single(result.Contents));
        Assert.Contains("Edge cache", content.Text);
    }

    /// <summary>
    /// Both halves on purpose. <c>posts://{id}</c> is templated, so it never appears in resources/list for
    /// anybody and an absent-only assertion would hold just as well with the scope granted — it would pass
    /// even if authorization were switched off entirely. Spiked before this was written:
    /// ListResourceTemplatesAsync IS filtered by AddAuthorizationFilters (without posts:read the list was
    /// [users://{id}]; with it, [posts://{id}, users://{id}]), so the present-with-scope half is real.
    /// The read calls pin the enforcement itself rather than only the advertisement.
    /// </summary>
    [Fact]
    public async Task A_scoped_resource_is_hidden_and_refused_without_its_scope()
    {
        await using var without = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools"));
        var hiddenTemplates = (await without.ListResourceTemplatesAsync()).Select(t => t.UriTemplate).ToList();

        Assert.DoesNotContain("posts://{id}", hiddenTemplates);
        Assert.Contains("users://{id}", hiddenTemplates);   // the list is not empty for an unrelated reason
        await Assert.ThrowsAnyAsync<McpException>(async () => await without.ReadResourceAsync("posts://1"));

        await using var with = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools posts:read"));
        var shownTemplates = (await with.ListResourceTemplatesAsync()).Select(t => t.UriTemplate).ToList();

        Assert.Contains("posts://{id}", shownTemplates);

        var result = await with.ReadResourceAsync("posts://1");
        Assert.Contains("Launch website", Assert.IsType<TextResourceContents>(Assert.Single(result.Contents)).Text);
    }

    [Fact]
    public async Task Serves_an_mcp_app_as_one_document()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.ReadResourceAsync("ui://mcp-app/projects");   // entries move with the mcp-app rebuild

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
            // The entry list moves to dashboard/posts/search/users with the mcp-app rebuild.
            ["ui://mcp-app/projects", "ui://mcp-app/search", "ui://mcp-app/users"],
            ui.Order());
    }
}
