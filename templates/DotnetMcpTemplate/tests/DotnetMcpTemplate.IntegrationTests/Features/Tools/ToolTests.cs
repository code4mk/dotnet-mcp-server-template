using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace DotnetMcpTemplate.IntegrationTests.Features.Tools;

[Collection(ServerCollection.Name)]
public sealed class ToolTests(TestAuthServerFactory factory) : IClassFixture<TestAuthServerFactory>
{
    private static string Text(CallToolResult result) => string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text));

    private const string AllScopes = "mcp:tools posts:read";

    [Fact]
    public async Task Lists_the_five_sample_tools()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", AllScopes));
        var names = (await client.ListToolsAsync()).Select(t => t.Name).Order().ToList();

        Assert.Equal(["list_posts", "list_users", "search", "show_dashboard", "whoami"], names);
    }

    [Fact]
    public async Task A_scoped_tool_is_hidden_and_refused_without_its_scope()
    {
        // list_posts returns the title and body of every post, so it carries posts:read like the resource
        // does. A tool that renders an MCP App is no different from any other tool here.
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools"));
        var names = (await client.ListToolsAsync()).Select(t => t.Name).Order().ToList();

        Assert.Equal(["list_users", "search", "show_dashboard", "whoami"], names);

        await Assert.ThrowsAnyAsync<McpException>(async () => await client.CallToolAsync(
            "list_posts", new Dictionary<string, object?> { ["request"] = new { ownerUserId = 1 } }));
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
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", AllScopes));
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
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", AllScopes));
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

        // Assert the numbers, not just the shape: "byOwner" appears in the schema whether or not the tool
        // ran. Owner 5 leads with four items, and the totals have to agree with DemoData.
        var summary = Assert.NotNull(result.StructuredContent);
        Assert.Equal(12, summary.GetProperty("totalItems").GetInt32());
        Assert.Equal(5, summary.GetProperty("owners").GetInt32());

        var top = summary.GetProperty("byOwner").EnumerateArray().First();
        Assert.Equal(5, top.GetProperty("ownerUserId").GetInt32());
        Assert.Equal(4, top.GetProperty("items").GetInt32());
        Assert.Equal("Noor Abadi", top.GetProperty("ownerName").GetString());
    }

    [Fact]
    public async Task A_null_string_argument_is_treated_as_an_omitted_one()
    {
        // Query is a non-nullable string with a default, which stops nothing: JSON null deserialises to null
        // and [StringLength] accepts it. Sending it explicitly used to reach .Trim() and surface as an
        // "unexpected error" with a correlation id.
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice", AllScopes));
        // Built as raw JSON on purpose. An anonymous object with a null member is dropped by the client's
        // serializer, so the obvious spelling of this test never puts a null on the wire at all.
        var explicitNull = await client.CallToolAsync("list_users", new Dictionary<string, object?>
        {
            ["request"] = JsonNode.Parse("""{"query": null}"""),
        });

        Assert.NotEqual(true, explicitNull.IsError);
        Assert.DoesNotContain("Correlation id", Text(explicitNull));

        // Null has to mean the same as "not sent": everyone, not nobody and not a crash.
        var omitted = await client.CallToolAsync("list_users", new Dictionary<string, object?>
        {
            ["request"] = new { },
        });

        var listed = Assert.NotNull(explicitNull.StructuredContent).GetProperty("totalCount").GetInt32();
        Assert.Equal(Assert.NotNull(omitted.StructuredContent).GetProperty("totalCount").GetInt32(), listed);
        Assert.True(listed > 0, "the fake API should return at least one user");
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
