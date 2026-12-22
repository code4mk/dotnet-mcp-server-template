using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;

namespace DotnetMcpTemplate.IntegrationTests.Features.Prompts;

[Collection(ServerCollection.Name)]
public sealed class PromptTests(TestAuthServerFactory factory) : IClassFixture<TestAuthServerFactory>
{
    [Fact]
    public async Task Prompt_embeds_service_data()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        var result = await client.GetPromptAsync("summarize_user", new Dictionary<string, object?> { ["userId"] = 1 });

        var text = string.Concat(result.Messages.Select(m => m.Content).OfType<TextContentBlock>().Select(c => c.Text));
        Assert.Contains("Leanne", text);
    }

    [Fact]
    public async Task A_scoped_prompt_is_hidden_and_refused_without_its_scope()
    {
        // post_status_report serialises a whole post into the prompt, so it carries posts:read like the
        // list_posts tool and the posts://{id} resource. Prompts are the one of the three where a
        // method-level policy had no precedent in this codebase, so both halves are asserted here.
        await using var without = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools"));
        var hidden = (await without.ListPromptsAsync()).Select(p => p.Name).ToList();

        Assert.DoesNotContain("post_status_report", hidden);
        Assert.Contains("summarize_user", hidden);   // the list is not empty for an unrelated reason

        await Assert.ThrowsAnyAsync<McpException>(async () =>
            await without.GetPromptAsync("post_status_report", new Dictionary<string, object?> { ["postId"] = 1 }));

        await using var with = await factory.ConnectAsync(TestAuth.Token("alice", "mcp:tools posts:read"));
        var shown = (await with.ListPromptsAsync()).Select(p => p.Name).ToList();

        Assert.Contains("post_status_report", shown);

        var result = await with.GetPromptAsync("post_status_report", new Dictionary<string, object?> { ["postId"] = 1 });
        var text = string.Concat(result.Messages.Select(m => m.Content).OfType<TextContentBlock>().Select(c => c.Text));
        Assert.Contains("Launch website", text);
    }

    [Fact]
    public async Task Prompt_arguments_are_validated()
    {
        await using var client = await factory.ConnectAsync(TestAuth.Token("alice"));
        await Assert.ThrowsAnyAsync<McpException>(async () =>
            await client.GetPromptAsync("summarize_user", new Dictionary<string, object?> { ["userId"] = 50 }));
    }
}
