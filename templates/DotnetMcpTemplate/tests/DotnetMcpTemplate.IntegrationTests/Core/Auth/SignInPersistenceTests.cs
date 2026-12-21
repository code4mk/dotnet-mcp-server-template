using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;

namespace DotnetMcpTemplate.IntegrationTests.Core.Auth;

/// <summary>Sign-ins live in the shared store, so a restart or deploy doesn't sign anyone out: the client refreshes and carries on.</summary>
[Collection(ServerCollection.Name)]
public sealed class SignInPersistenceTests
{
    [Fact]
    public async Task Refresh_works_after_a_restart()
    {
        OidcSignIn.Result signIn;
        await using (var before = new OidcProxyServerFactory())
        {
            signIn = await OidcSignIn.SignInAsync(before);
        }

        // New process, same store: the client registration, the session and the refresh token are still there.
        await using var after = new OidcProxyServerFactory();
        var browser = OidcSignIn.Browser(after);
        var refreshed = await OidcSignIn.TokenAsync(browser, OidcSignIn.Refresh(signIn.RefreshToken, signIn.ClientId));

        await using var mcp = await after.ConnectAsync(refreshed.GetProperty("access_token").GetString());
        var whoami = await mcp.CallToolAsync("whoami");
        Assert.NotEqual(true, whoami.IsError);
    }
}
