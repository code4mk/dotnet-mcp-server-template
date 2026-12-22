using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;
using ModelContextProtocol.Protocol;

namespace DotnetMcpTemplate.IntegrationTests.Features.Tools;

[Collection(ServerCollection.Name)]
public sealed class ToolTests(TestAuthServerFactory factory) : IClassFixture<TestAuthServerFactory>
{
    private static string Text(CallToolResult result) => string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    [Fact]
    public async Task Lists_the_five_sample_tools()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var names = (await client.ListToolsAsync()).Select(t => t.Name).Order().ToList();

        Assert.Equal(["list_posts", "list_users", "search", "show_dashboard", "whoami"], names);
    }

    [Fact]
    public async Task Whoami_returns_the_signed_in_user()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.CallToolAsync("whoami");

        Assert.NotEqual(true, result.IsError);
        Assert.Contains("alice", Text(result));
    }

    [Fact]
    public async Task Invalid_arguments_return_a_fixable_tool_error()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.CallToolAsync("search", new Dictionary<string, object?> { ["query"] = "a", ["limit"] = 99 });

        Assert.True(result.IsError);
        Assert.Contains("query", Text(result));
        Assert.Contains("limit", Text(result));
    }

    [Fact]
    public async Task A_cross_field_rule_is_reported_like_any_other()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.CallToolAsync("list_posts", new Dictionary<string, object?>
        {
            ["request"] = new { page = 200, pageSize = 50 },
        });

        Assert.True(result.IsError);
        Assert.Contains("ownerUserId", Text(result));
    }

    [Fact]
    public async Task A_tool_backed_by_the_sample_api_returns_a_page()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.CallToolAsync("list_posts", new Dictionary<string, object?>
        {
            ["request"] = new { ownerUserId = 1 },
        });

        Assert.NotEqual(true, result.IsError);
        Assert.Contains("Launch website", Text(result));
    }

    [Fact]
    public async Task A_tool_backed_by_demo_data_needs_no_external_call()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.CallToolAsync("show_dashboard");

        Assert.NotEqual(true, result.IsError);
        Assert.Contains("byOwner", Text(result));
    }

    [Fact]
    public async Task Search_needs_no_scope_and_its_hits_point_at_demo_resources()
    {
        // "Public" here means no scope policy, not no sign-in: the MCP endpoint requires an authenticated
        // user either way. This token carries the bare mcp:tools scope and nothing else.
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools"));
        var result = await client.CallToolAsync("search", new Dictionary<string, object?> { ["query"] = "cache" });

        Assert.NotEqual(true, result.IsError);
        Assert.Contains("demo://", Text(result));
    }
}
