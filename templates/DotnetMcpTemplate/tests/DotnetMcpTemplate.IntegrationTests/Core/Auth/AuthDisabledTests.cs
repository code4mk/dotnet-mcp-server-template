using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;
using ModelContextProtocol.Protocol;

namespace DotnetMcpTemplate.IntegrationTests.Core.Auth;

/// <summary>AUTH_ENABLE=false (APP_ENV=dev only): tools can be tried without an identity provider.</summary>
[Collection(ServerCollection.Name)]
public sealed class AuthDisabledTests
{
    [Fact]
    public async Task Tools_run_as_the_developer_user_without_a_token()
    {
        await using var factory = new AuthDisabledServerFactory();
        await using var client = await factory.ConnectAsync(null);

        var result = await client.CallToolAsync("whoami");

        Assert.NotEqual(true, result.IsError);
        Assert.Contains("dev-user", string.Concat(result.Content.OfType<TextContentBlock>().Select(c => c.Text)));
    }
}
