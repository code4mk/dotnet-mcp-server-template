using DotnetMcpTemplate.Core.Common.Settings;

namespace DotnetMcpTemplate.Core.Auth;

public sealed class AuthSettings : IEnvSettings
{
    /// <summary>
    /// true: MCP clients sign in through the OAuth proxy at your identity provider, and every MCP request needs a
    /// token. false: no login, a fixed developer user is signed in instead; only allowed when APP_ENV=dev.
    /// </summary>
    [ConfigurationKeyName("AUTH_ENABLE")]
    public bool Enabled { get; init; } = true;
}
