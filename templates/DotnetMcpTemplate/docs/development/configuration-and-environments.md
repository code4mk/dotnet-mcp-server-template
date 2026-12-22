# Configuration and environments

All configuration comes from environment variables, usually from `.env` at the repository root
(same pattern as dotnet-api-template). `appsettings.json` only holds logging levels.

- `.env.example` is committed and lists every variable. `.env` and `.env.*` are ignored by git.
- Precedence: real environment variables (Docker, CI, shell) → `.env` → defaults in the settings classes.
- `APP_ENV` (`dev` | `stage` | `prod`) sets the ASP.NET Core environment.

## Typed settings

A class marked `IEnvSettings` is registered and validated automatically at startup, like pydantic `BaseSettings`:

```csharp
public sealed class PaymentSettings : IEnvSettings
{
    [ConfigurationKeyName("PAYMENTS_BASE_URL")]
    [Required, Url]
    public string BaseUrl { get; init; } = string.Empty;
}
```

Inject it directly (`PaymentSettings settings`). Startup fails with every problem listed by variable name.
Settings that only apply when a feature is on (`OidcSettings` and `OidcProxySettings` with `AUTH_ENABLE=true`,
`RedisSettings`, one API client's) are not marked; they are registered with that feature, so unused ones need no values.

## Main variables

| Variable | Default | Purpose |
| --- | --- | --- |
| `APP_ENV` | `dev` | Environment |
| `APP_PORT` | `5080` | Listening port (also Docker) |
| `APP_URL` | `http://localhost:${APP_PORT}` | Public URL; token audience and issuer. Set it behind a proxy |
| `MCP_SERVER_NAME`, `MCP_PATH`, `MCP_INSTRUCTIONS` | | MCP server identity and endpoint |
| `AUTH_ENABLE` | `true` | `false`: no login, a fixed developer user (dev only) |
| `MCP_UI_DIR` | `ui` next to the app | The MCP Apps build from `mcp-app/` |
| `OIDC_*` | | Identity provider (see authentication-and-authorization.md) |
| `AUTH_*` | | OAuth proxy: signing key, lifetimes, redirect URIs, consent |
| `REDIS_*` | `localhost:6379` | Redis: sign-ins (unless `AUTH_ENABLE=false`), and your own use (see [Redis](redis.md)) |
| `{PREFIX}_*` | | One set per API client (see api-clients.md) |
