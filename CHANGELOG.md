# Changelog

## [4.0.0] - 2026-12-24

Breaking in two places that do not affect a project already generated: a setting is gone, and the MCP Apps
workspace moves to Suku 3. The reason to take this release is the first item — on some hosts, every MCP App
in 3.0.0 renders empty.

### Fixed

- **MCP Apps showed no data on hosts that do not send `toolInfo`.** A host delivers a view's first screenful
  in two messages: the result as `ui/notifications/tool-result`, and the identity of the call that produced
  it in `hostContext.toolInfo`. The spec marks `toolInfo` optional. Suku 2 required it, so on a host that
  omitted it `useToolInvocation()` returned null while holding the result, and all four views fell through
  to "No data was passed to this view" with a correct server on the wire. Fixed upstream in Suku 3, where an
  invocation is reported on evidence that a call happened rather than proof of which call it was. Nothing in
  the C# changed: the tool's `_meta.ui.resourceUri`, the `text/html;profile=mcp-app` resource and the
  structured content were right all along.

### Changed

- **`mcp-app/` requires `@code4mk-dev/mcp-suku-*` 3.** `SukuInvocation.tool` and `toolName` are now
  `Tool | undefined` and `string | undefined`, because a host may never name the call. No view here switches
  on the name, so none needed changing — but a project that added one needs a `default` branch, or better,
  should read `invocation.result` and ignore the name. Run `pnpm install && pnpm build` in `mcp-app/`.

### Removed

- **`MCP_INSTRUCTIONS`**, with the `Instructions` setting and the assignment to `ServerInstructions`. The
  server no longer sends instructions to clients: `initialize` answers with `capabilities`, `protocolVersion`
  and `serverInfo` and nothing else. It is one line in `McpSetup.cs` to put back, hardcoded or behind a new
  setting.
- **Two blank keys in `.env.example`**, `MCP_INSTRUCTIONS=` and `MCP_UI_DIR=`. Both were optional and both
  already meant, when empty, exactly what an absent key means. `MCP_UI_DIR` is still described in
  `configuration-and-environments.md` and `mcp-apps.md`.

### Fixed in the docs

- The quick start told a new user to set `MCP_AUTH_MODE`, which 2.0 replaced with `AUTH_ENABLE`. Setting the
  retired name left authentication on, so the first run promised without an identity provider answered every
  request with a 401 and nothing named the key that would have turned it off.

## [3.0.0] - 2026-12-22

Breaking. The tool surface is smaller and renamed, one scope is renamed, and two resources and a prompt change
their URIs. Nothing in the plumbing moved: if you have added your own tools, services or policies, they are
untouched. Update any client that calls the sample tools by name.

### Changed

- **Seven tools become five**: `whoami`, `list_users`, `list_posts`, `show_dashboard` and `search`. Four of
  them open an MCP App, and `list_posts` needs the `posts:read` scope. `search_users` is now `list_users`
  and its `query` is optional — omit it to list everyone — and `show_projects_dashboard` is now
  `show_dashboard`.
- **Two tools read an in-memory workspace instead of the sample API.** `show_dashboard` and `search` answer
  from `Services/Demo/DemoData.cs`, while `list_users` and `list_posts` still call JSONPlaceholder over HTTP.
  The contrast is the point: a tool that has to deal with a network call and one that does not are different
  to write and different to test, and a template that shows only one leaves the other to be imagined.
- **`search` hits point at `demo://{id}`**, a new public resource, instead of at project URIs. A hit the
  caller cannot read is worse than no hit, and `search` needs no scope, so neither does the resource behind it.
- **The `projects:write` scope is now `posts:read`** (`AppScopes.ProjectsWrite` -> `PostsRead`). Gating a read
  behind a write-named scope made no sense in a template meant to be read, and with `create_project` gone
  there was no writer left to name it after. It guards everything that returns post content: the
  `posts://{id}` resource, the `list_posts` tool and the `post_status_report` prompt. `list_posts` renders an
  MCP App, which makes it the template's example that carrying a UI does not exempt a tool from a scope.
- **`projects://{id}` is now `posts://{id}`** and **`project_status_report` is now `post_status_report`**.
- **The UI entries are `dashboard`, `posts`, `users` and `search`** — `ui://mcp-app/<entry>` — replacing
  `projects`, `users` and `search`.

### Removed

- `list_projects`, `create_project` and `get_user`, with `IProjectService`, `ProjectDto`, `ProjectsSummary`,
  `OwnerProjectCount` and `CreateProjectRequest`. Users are still readable one at a time at `users://{id}`.

### Added

- `PostDto`, `DashboardSummary`, `OwnerItemCount`, `StatusCount`, `ListPostsRequest`, `ListUsersRequest`,
  `IPostService`, `IDashboardService` and the `demo://{id}` resource.
- **A cross-field validation rule that is actually reachable.** `ListPostsRequest` rejects paging deeper than
  500 items, comparing `Page` with `PageSize` — the kind of rule an attribute cannot express. It replaces
  `CreateProjectRequest` as the template's `IValidatableObject` example, and there is now also a test for the
  case where a single-field attribute fails first and the cross-field rule is correctly not reported.
- Tests for the scoped resource that assert **both** that it is hidden without `posts:read` **and** that it
  appears with it. A templated resource never shows up in `resources/list` at all, so an absence-only
  assertion would have passed with authorization switched off entirely.

## [2.0.2] - 2026-12-22

A patch release: three defects, no change to any tool, resource or prompt. Nothing in an existing project has to
change beyond taking the new MCP Apps build.

### Fixed

- **`dotnet watch` no longer opens with an error.** Every run began `Failed to read
  '.../staticwebassets.development.json'`. The server has no `wwwroot` and never calls `UseStaticFiles`, so static
  web assets discovery finds nothing; the SDK then skips writing that manifest while still expecting it, and watch
  read a file that is never created. The feature is now off (`StaticWebAssetsEnabled`), which costs the project
  nothing — the MCP Apps build reaches `bin/` through its own `None` item.
- **A view no longer flashes an empty state at the reader who just opened it.** The data arrives as a host
  notification a moment after the panel first renders, and all three views read that gap as "nothing to show", so
  every open began with "Open this from the … tool." They now show the loading skeleton while the runtime
  connects, the error if it fails, and the empty state only once the runtime is ready and genuinely has no
  invocation — a standalone preview — where it states the fact and names the tool instead of giving an
  instruction. The logic is shared, so the views cannot drift apart.
- **`pnpm build` is quiet again.** Six Rollup warnings about `@__PURE__` comments in zod were noise no project
  could act on, and noise is how a real warning gets missed. Only that warning, and only from `node_modules`, is
  filtered: the same mistake in your own `src/` still prints.

## [2.0.1] - 2026-12-22

A patch release. Nothing in an existing project has to change; the fixes land in projects scaffolded from here on.

### Fixed

- **A scaffolded project's first CI run no longer fails.** The MCP App was named after the template, so
  `dotnet new` rewrote that name inside the committed UI build while the bundle filenames kept their old content
  hashes. The first `pnpm build` re-hashed them and the `mcp-app` workflow's up-to-date check failed on a
  repository nobody had touched. The app is now the fixed literal `mcp-app`, which no template replacement can
  reach, so the committed build stays valid as scaffolded. Resource URIs are `ui://mcp-app/projects`,
  `ui://mcp-app/search` and `ui://mcp-app/users` in every project; they no longer carry the project name.
- **The Docker image and Compose project placeholder is now `dotnetmcptemplate-image`.** It used to share one
  literal with the MCP App name, which is what tangled the two together above. `dotnet new` still renames it to
  the project's slug.
- **The UI bundle's path-traversal guard is covered by its test.** The test asserted only the exception type, and
  a neighbouring check threw the same type, so the guard could be deleted outright and the test still passed.

### Security

- **Microsoft.Bcl.Cryptography is pinned to 10.0.16**, resolving CVE-2026-128145
  ([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), high, denial of service). It arrives
  through `Microsoft.IdentityModel.Tokens` and previously resolved to 10.0.2, so a scaffolded build opened with 8
  NU1903 warnings.

## [2.0.0] - 2026-12-22

Breaking. The configuration surface is much smaller, the MCP Apps workspace is new, and one folder was renamed.
Everything below changes an existing project: update `.env` and the names in code before upgrading.

### Changed

- **Sign-ins live in Redis only.** `AUTH_STORE` and `AUTH_STORE_PATH` are gone with the file and in-memory stores,
  and Redis is configured by parts: `REDIS_HOST` (one or several), `REDIS_PORT`, `REDIS_USER`, `REDIS_PASSWORD`,
  `REDIS_DATABASE`, `REDIS_SSL`, `REDIS_CLUSTER` in place of `REDIS_URL`.
- **One auth path.** `AUTH_PROVIDER` and `MCP_AUTH_MODE` are replaced by `AUTH_ENABLE=true|false`; false signs in a
  fixed developer user and is refused outside `APP_ENV=dev`. The `jwt` resource-server provider and the
  `IAuthProvider` abstraction are gone.
- **The IdP decides how long a token lives.** The server's access token now expires with the IdP's (60 minutes when
  the IdP sends no `expires_in`, never more than 24 hours), so `AUTH_TOKEN_LIFETIME_MINUTES` is gone, as are
  `AUTH_REFRESH_TOKEN_LIFETIME_DAYS`, `AUTH_REFRESH_REUSE_SECONDS` and `AUTH_CONSENT_REMEMBER_DAYS`: the session
  (30 days), the refresh reuse window (30 s) and remembered consent (30 days) are constants in `AuthLifetimes`.
- **`OIDC_TOKEN_CLAIMS` is gone.** Server tokens carry the standard identity claims; any other IdP claim goes in
  through an `ITokenClaimsEnricher`.
- **`OIDC_USERINFO` is a bool, default false.** The identity is the ID token alone unless it is on, and with it on a
  missing endpoint or a failed call fails the sign-in instead of passing silently.
- **API clients need only a base URL.** `{PREFIX}_TIMEOUT_SECONDS`, `{PREFIX}_RETRY_COUNT`,
  `{PREFIX}_RETRY_UNSAFE_METHODS` and `{PREFIX}_HEADERS` are gone (30 s per attempt and 3 retries on safe methods
  are constants in `ApiClientRegistration`), and `{PREFIX}_AUTH` becomes an `AddApiClient` argument. All five auth
  handlers and their credential variables stay, including the signed-in user's IdP token.
- **`Capabilities/` is now `Features/`.** In MCP, capabilities are the flags negotiated in `initialize`, not the
  tools, resources and prompts themselves.
- **MCP Apps come from `mcp-app/`**, a [Suku](https://github.com/code4mk/mcp-apps-suku) project with one directory
  per tool, replacing the hand-written `ui/` workspace. The build moves from `src/DotnetMcpTemplate/ui_dist/` to
  `src/DotnetMcpTemplate/ui/`, and `MCP_UI_DIST_DIR` becomes `MCP_UI_DIR`. The server reads `suku-manifest.json`,
  registers a `ui://<app>/<entry>` resource per entry and inlines its assets into one document, so a new view needs
  no C# beyond the tool's `[McpAppUi]`. Views for `show_projects_dashboard`, `search_users` and `search`.
- **`search` returns an object** (`SearchResults`) rather than a bare array, because structured content cannot be an
  array; `search_users` returns structured content too.

### Removed

- `docs/development/custom-auth-providers.md`, with the provider abstraction it described.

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
  encrypted IdP tokens), consent page in the style of the FastMCP OAuth proxy, `jwt` resource-server provider,
  extensible `IAuthProvider`, dev mode. Any MCP client can register: no redirect URI allow-list, only redirect URIs
  unsafe for OAuth are refused (non-loopback `http`, `javascript:`, `data:`, `file:`). Scopes are defined in code
  (`Core/Auth/AppScopes.cs`); clients get only the scopes they request. No IdP-specific role or group mapping: copy
  any IdP claim with `OIDC_TOKEN_CLAIMS` and use it in a policy.
- **Users and claims:** `AppUser` in tools, services, middleware, endpoints and filters. `ISignInHandler` runs once
  per sign-in with the ID token and userinfo apart and the IdP access token: call your backend, store `SessionData`,
  or deny. `ITokenClaimsEnricher` shapes the server token at sign-in and on every refresh (protected claims can't be
  changed).
- **Users sign in once:** rotating refresh tokens renew expired access tokens; every refresh extends the session and
  the client registration; a 30-second reuse window (`AUTH_REFRESH_REUSE_SECONDS`) makes concurrent refreshes and
  retries safe; sign-ins are stored in files by default (`AUTH_STORE=file`, a `/data` volume in Docker) so restarts
  and deploys don't sign anyone out, or in Redis for several instances.
- **MCP Apps UI** (`ui/`): ext-apps 2, React 19, Vite 8, Tailwind 4. One folder per view, shared host connection
  (`useToolOutput`, `useCallTool`, `useMcpApp`), host theme tokens, zod-validated tool outputs, failed / cancelled
  results shown in the view, dev sandbox with sample data (left out of production bundles), per-entry or full
  builds. Sample `projects-dashboard` with drill-down through `list_projects`.
- **Redis** (optional): one shared StackExchange.Redis 3 connection for the auth store and your own code;
  `REDIS_URL` as a `redis://` / `rediss://` URL or a connection string (cluster, Sentinel, TLS); `IRedisConnectionFactory`
  to connect any vendor with code (Azure Entra ID, AWS, GCP, client certificates); `redis` check in `GET /health`.
- **Typed API clients** (`ApiClient` base) with env-configured auth (`bearer`, `api_key`, `basic`,
  `client_credentials`, user token), retries, circuit breaker, timeouts, correlation ids.
- **Settings:** `.env` (DotNetEnv) plus typed settings validated at startup; `APP_PORT`, `APP_URL`; dual-stack
  listening (`localhost`, `127.0.0.1`, `[::1]`); startup logs the public URL; minimal JSON server info at `/`.
- **Dev loop:** `dotnet watch` and `pnpm run watch`; rebuilt MCP App bundles are served without a restart.
- **Tests:** unit, integration (a real MCP client, including the full OAuth flow against a fake IdP) and
  architecture tests.
- **Ship:** multi-stage Dockerfile (optional UI build), Compose, GitHub Actions (build, test, UI bundle check,
  Docker), `global.json`, central package management.
- **Docs:** 12 guides indexed by task (`docs/development/README.md`) and 4 ADRs.
