using DotnetMcpTemplate.IntegrationTests.TestInfrastructure;

namespace DotnetMcpTemplate.IntegrationTests.Core.Auth;

/// <summary>The server's access token expires with the IdP's, so a client never holds one longer than the sign-in.</summary>
[Collection(ServerCollection.Name)]
public sealed class TokenLifetimeTests(McpServerFactory factory) : IClassFixture<McpServerFactory>
{
    [Fact]
    public async Task Expires_in_follows_the_identity_provider()
    {
        McpServerFactory.Idp.ExpiresIn = 120;
        try
        {
            var signIn = await OidcSignIn.SignInAsync(factory);

            Assert.InRange(signIn.Tokens.GetProperty("expires_in").GetInt32(), 60, 120);
        }
        finally
        {
            McpServerFactory.Idp.ExpiresIn = 3600;
        }
    }

    [Fact]
    public async Task An_identity_provider_without_expires_in_falls_back_to_an_hour()
    {
        McpServerFactory.Idp.ExpiresIn = 0;   // no usable expiry: the IdP token is already expired
        try
        {
            var signIn = await OidcSignIn.SignInAsync(factory);

            Assert.Equal(3600, signIn.Tokens.GetProperty("expires_in").GetInt32());
        }
        finally
        {
            McpServerFactory.Idp.ExpiresIn = 3600;
        }
    }
}
