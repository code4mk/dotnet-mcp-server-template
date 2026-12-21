using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;
using ModelContextProtocol.Protocol;

namespace DotnetMcpTemplate.IntegrationTests.Core.Auth;

/// <summary>Without OIDC_USERINFO the IdP's userinfo endpoint isn't called: the identity is the ID token's.</summary>
[Collection(ServerCollection.Name)]
public sealed class UserInfoTests
{
    [Fact]
    public async Task The_id_token_alone_is_the_identity()
    {
        await using var factory = new IdTokenOnlyServerFactory();
        var signIn = await OidcSignIn.SignInAsync(factory);

        await using var mcp = await factory.ConnectAsync(signIn.AccessToken);
        var whoami = await mcp.CallToolAsync("whoami");
        var text = string.Concat(whoami.Content.OfType<TextContentBlock>().Select(c => c.Text));

        Assert.Contains("Alice", text);
        Assert.DoesNotContain("Alice Example", text);   // the userinfo name, which would otherwise win
    }
}
