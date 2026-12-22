# Changelog

## [1.0.0] - 2026-09-27

First release.

### Added

- **MCP server** on ASP.NET Core (.NET 10) with ModelContextProtocol.AspNetCore 2.0: stateless Streamable HTTP;
  tools, resources (templated, direct, MCP App `ui://`) and prompts discovered from attributes; structured content.
- **Layout:** `Capabilities/` (tools, resources, prompts), `Services/`, `Models/`, `Integrations/` (external API
  clients), `Core/` (auth, MCP setup and filters, validation, settings, errors, server info). Namespaces follow
  folders; tests mirror the source tree; architecture tests enforce the call direction and auth on every item.
- **Validation** of every tool and prompt call (data annotations, nested objects, `IValidatableObject`), returned as
  errors the model can fix.
- **Auth:** OIDC proxy for any OIDC identity provider (dynamic client registration, PKCE, ID token + userinfo merge,
  encrypted IdP tokens), consent page in the style of the FastMCP OAuth proxy, and `AUTH_ENABLE=false` for local
  development (a fixed developer user, dev only). Any MCP client can register: no redirect URI allow-list, only
  redirect URIs unsafe for OAuth are refused (non-loopback `http`, `javascript:`, `data:`, `file:`). Scopes are defined in code
  (`Core/Auth/AppScopes.cs`); clients get only the scopes they request. No IdP-specific role or group mapping: put
  any IdP claim in the token with an `ITokenClaimsEnricher` and use it in a policy.
- **Users and claims:** `AppUser` in tools, services, middleware, endpoints and filters. `ISignInHandler` runs once
  per sign-in with the ID token and userinfo apart and the IdP access token: call your backend, store `SessionData`,
  or deny. `ITokenClaimsEnricher` shapes the server token at sign-in and on every refresh (protected claims can't be
  changed).
- **Users sign in once:** the server's access token expires with the IdP's; rotating refresh tokens renew it; every
  refresh extends the session and the client registration; a 30-second reuse window makes concurrent refreshes and
  retries safe; sign-ins are stored in Redis, so restarts and deploys don't sign anyone out and every instance shares
  them.
- **MCP Apps** (`mcp-app/`): a Suku project on the MCP Apps SDK 2 (React 19, Vite, Tailwind 4), one directory per
  tool. The server reads `suku-manifest.json`, registers a `ui://` resource per entry and inlines its assets into
  one document. Typed tool contract, host theme, fixtures with scenarios for `pnpm dev` (no server, no host).
  Views for `show_projects_dashboard` (drill-down through `list_projects`), `search_users` and `search`.
- **Redis** (holds the sign-ins of `AUTH_PROVIDER=oidc`): one shared StackExchange.Redis 3 connection for the auth
  store and your own code; configured by parts (`REDIS_HOST` with one or several hosts, `REDIS_PORT`, `REDIS_USER`,
  `REDIS_PASSWORD`, `REDIS_DATABASE`, `REDIS_SSL`, `REDIS_CLUSTER`); `IRedisConnectionFactory` to connect any vendor
  with code (Azure Entra ID, AWS, GCP, client certificates); `redis` check in `GET /health`.
- **Typed API clients** (`ApiClient` base): a base URL per client, the auth chosen at registration (`bearer`,
  `api_key`, `basic`, `client_credentials`, the user's IdP token) with its credentials from the environment, retries,
  circuit breaker, timeouts, correlation ids.
- **Settings:** `.env` (DotNetEnv) plus typed settings validated at startup; `APP_PORT`, `APP_URL`; dual-stack
  listening (`localhost`, `127.0.0.1`, `[::1]`); startup logs the public URL; minimal JSON server info at `/`.
- **Dev loop:** `dotnet watch` and `pnpm run watch`; rebuilt MCP App bundles are served without a restart.
- **Tests:** unit, integration (a real MCP client, including the full OAuth flow against a fake IdP) and
  architecture tests.
- **Ship:** multi-stage Dockerfile (optional UI build), Compose, GitHub Actions (build, test, UI bundle check,
  Docker), `global.json`, central package management.
- **Docs:** 12 guides indexed by task (`docs/development/README.md`) and 4 ADRs.
