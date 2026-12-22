# DotnetMcpTemplate

A [Model Context Protocol](https://modelcontextprotocol.io) server on ASP.NET Core (.NET 10) with the official MCP C#
SDK 2.0. It exposes tools, resources and prompts over Streamable HTTP, signs users in through any OpenID Connect
identity provider, and renders interactive views in the chat with MCP Apps.

- [Quick start](#quick-start)
- [Endpoints](#endpoints)
- [Configuration](#configuration)
- [Authentication](#authentication)
- [Connecting clients](#connecting-clients)
- [MCP App UI](#mcp-app-ui)
- [Project structure](#project-structure)
- [Development](#development)
- [Testing](#testing)
- [Docker](#docker)
- [Documentation](#documentation)
- [Troubleshooting](#troubleshooting)

## Quick start

**Requirements:** [.NET 10 SDK](https://dotnet.microsoft.com/download) (version pinned in `global.json`).
Optional: Docker; Node 22+ with pnpm (`corepack enable`) for the MCP App UI.

```bash
cp .env.example .env
```

Set `AUTH_ENABLE=false` in `.env` for a first run without an identity provider (only allowed with `APP_ENV=dev`),
then start the server:

```bash
dotnet run --project src/DotnetMcpTemplate
# info: Server running at http://localhost:5080
```

Try it with the MCP Inspector:

```bash
npx @modelcontextprotocol/inspector
# Transport: Streamable HTTP · URL: http://localhost:5080/mcp · Connect → Tools → List Tools
```

## Endpoints

| Path | Purpose |
| --- | --- |
| `/mcp` | MCP endpoint (Streamable HTTP, stateless). Change with `MCP_PATH` |
| `/` | Server info: `{ name, version, status, mcp }` |
| `/health` | Health check for load balancers and orchestrators |
| `/.well-known/oauth-protected-resource/mcp` | Protected resource metadata (tells clients where to sign in) |
| `/.well-known/oauth-authorization-server` | OAuth metadata of the built-in OIDC proxy |
| `/oauth/*` | OIDC proxy: register, authorize, consent, callback, token |

## Configuration

All settings are environment variables, usually from `.env` (never committed; `.env.example` lists every variable).
Real environment variables (Docker, CI, shell) take precedence. Settings are validated at startup and every problem
is reported by variable name.

| Variable | Default | Purpose |
| --- | --- | --- |
| `APP_ENV` | `dev` | `dev`, `stage` or `prod` |
| `APP_PORT` | `5080` | Listening port (IPv4 and IPv6: `localhost`, `127.0.0.1`, `[::1]`) |
| `APP_URL` | `http://localhost:{APP_PORT}` | Public URL; set it behind a reverse proxy |
| `MCP_SERVER_NAME`, `MCP_PATH`, `MCP_INSTRUCTIONS` | | Server identity and endpoint |
| `AUTH_ENABLE` | `true` | `false` signs in a fixed developer user instead (dev only) |
| `OIDC_*` | | Identity provider: discovery URL, client id and secret, scopes, claims |
| `AUTH_*` | | Token signing key and lifetimes, allowed redirect URIs, consent |
| `REDIS_*` | `localhost:6379` | Redis holding the sign-ins (required unless `AUTH_ENABLE=false`): host, port, user, password, database, TLS, cluster |
| `SAMPLE_API_BASE_URL` | | Example external API client; one `{PREFIX}_*` set per API |

Details: [configuration guide](docs/development/configuration-and-environments.md).

## Authentication

The server is the OAuth authorization server for MCP clients and signs users in at your
identity provider (Entra ID, Google, Auth0, Okta, Keycloak, Zitadel, ...):

1. Register one web application at the identity provider with the redirect URI
   `http://localhost:5080/oauth/callback` (in general `${APP_URL}/oauth/callback`).
2. Set `OIDC_DISCOVERY_URL`, `OIDC_CLIENT_ID` and `OIDC_CLIENT_SECRET` in `.env`, and `AUTH_ENABLE=true`.
3. Point `REDIS_HOST` at a Redis: sign-ins are stored there (`docker run -p 6379:6379 redis:7-alpine` for local work).
4. Connect a client: it registers, shows the consent page, and sends you to the identity provider to sign in.

Tools, resources and prompts declare `[Authorize]` or `[AllowAnonymous]`. Inject `AppUser` anywhere (tools, services,
middleware, endpoints) to read the user's claims. Call your backend once per sign-in with an `ISignInHandler` (sync
users, fetch permissions, deny access) and shape the token with an `ITokenClaimsEnricher`
([users and claims](docs/development/users-and-claims.md)). Scopes are defined in
`Core/Auth/AppScopes.cs` and policies in `Core/Auth/Policies.cs`.

**Users sign in once.** Expired access tokens are renewed with rotating refresh tokens, every refresh extends the
session, and sign-ins are stored in Redis ([Redis guide](docs/development/redis.md)), so restarts and deploys don't
sign anyone out. Several instances share one Redis and need the same `AUTH_TOKEN_SIGNING_KEY`. See
[staying signed in](docs/development/authentication-and-authorization.md#staying-signed-in).

Details: [authentication and authorization](docs/development/authentication-and-authorization.md).

## Connecting clients

The server URL is `APP_URL` + `MCP_PATH`, for example `https://mcp.example.com/mcp`.

| Client | How |
| --- | --- |
| Claude (claude.ai, Desktop) | Settings → Connectors → Add custom connector → the URL |
| VS Code | `.vscode/mcp.json`: `{ "servers": { "my-server": { "type": "http", "url": "…/mcp" } } }` |
| Cursor | `~/.cursor/mcp.json`: `{ "mcpServers": { "my-server": { "url": "…/mcp" } } }` |
| MCP Inspector | `npx @modelcontextprotocol/inspector` → Streamable HTTP → the URL |

Any MCP client can connect; there is no allow-list. Only unsafe redirect URIs are refused (`http` outside localhost,
`javascript:`, `data:`, `file:`), and the consent page shows every new client. Details:
[connecting clients](docs/development/connecting-clients.md).

## MCP App UI

MCP Apps let a tool render an interactive view inside the conversation. The views live in `mcp-app/`, a
[Suku](https://github.com/code4mk/mcp-apps-suku) project (React 19, Vite, Tailwind 4, MCP Apps SDK 2). One
directory per tool builds into `src/DotnetMcpTemplate/ui/`, and the server registers each entry as a `ui://`
resource from the build's manifest. The build is committed, so the server runs without Node; you only need the
UI toolchain to change a view.

| Entry | Opened by | What it shows |
| --- | --- | --- |
| `dashboard` | `show_dashboard` | The demo workspace by owner and status |
| `posts` | `list_posts` | A page of posts, paging through the same tool (needs `posts:read`) |
| `users` | `list_users` | A page of users, paging through the same tool |
| `search` | `search` | Hits, each naming a resource the host can read |

### Setup

```bash
corepack enable        # once per machine: provides pnpm
cd mcp-app
pnpm install
```

### Develop

**On fixtures** (no server, no host, no login). Every view renders from `mcp-app/src/mocks/`, with an inspector
for switching scenarios — empty, slow, failing, opened on its own, dark:

```bash
cd mcp-app
pnpm dev
```

Edits hot-reload. This is the fastest loop for layout and interaction work.

**With the server** (real data, real tool calls):

```bash
# terminal 1: server with hot reload
dotnet watch --project src/DotnetMcpTemplate

# terminal 2: rebuild on save
cd mcp-app && pnpm build
```

In development the server reads the build straight from `src/DotnetMcpTemplate/ui/`, so a rebuilt entry is
served on the next `resources/read` without a restart. Open a view from an MCP client that supports MCP Apps by
asking it to run the tool (e.g. "show the dashboard").

### Build

```bash
cd mcp-app
pnpm build             # build every entry, then validate
pnpm typecheck         # types only
npx suku entries       # entries, URIs, fixture coverage
pnpm preview           # serve the build as a host would see it
```

Output: `src/DotnetMcpTemplate/ui/` — one directory per entry plus `suku-manifest.json`. **Commit it with your
UI changes.** CI fails when it doesn't match the source. The Docker image rebuilds from `mcp-app/pnpm-lock.yaml`
as well.

### Add a view

1. Create `mcp-app/src/tools/<entry>/index.tsx` and `view.tsx` (copy an existing pair). The directory name is
   the entry id.
2. Declare the tool in `src/types.ts` — in the `SukuToolMap` **and** in the `AssertToolsTyped` union below
   it, which is not optional: a tool left out of the union is silently unchecked rather than an error. Add
   its fixture to `src/mocks/index.ts` and type its response in `src/contract.ts`.
   The `input` type mirrors the **C# method signature**, request record included: `ListPosts(ListPostsRequest
   request, ...)` is called with `{ request: { ... } }`, while `Search(string query, int limit)` takes its
   parameters flat. Nothing cross-checks the two languages, so a flat declaration of a wrapped tool
   type-checks, works against the fixtures, and fails on the real server with `request is required`.
3. Put `[McpAppUi(ResourceUri = "ui://mcp-app/<entry>")]` and `UseStructuredContent = true` on
   the tool that opens it. The resource itself needs no C# change: it comes from the manifest.
4. `pnpm build` and commit the output.

Patterns (invocation, calling tools, theming): [mcp-app/README.md](mcp-app/README.md) ·
[MCP Apps guide](docs/development/mcp-apps.md).

## Project structure

```text
.
├── src/DotnetMcpTemplate/
│   ├── Program.cs
│   ├── Features/         What the server exposes (thin): Tools/, Resources/, Prompts/
│   ├── Services/         Business logic
│   ├── Models/           Request / response DTOs
│   ├── Integrations/     One folder per external API (typed client + its models), IntegrationsSetup.cs
│   ├── Core/             Plumbing you rarely touch
│   │   ├── ApiClients/     ApiClient base, registration, resilience, auth handlers
│   │   ├── Auth/           OIDC proxy, dev sign-in, scopes, policies, AppUser
│   │   ├── Mcp/            Server setup, handler registry, Filters/ (logging, errors), Apps/ (bundles)
│   │   ├── Redis/          Shared Redis connection, IRedisConnectionFactory (your vendor), health check
│   │   ├── Validation/     Argument validation for every call
│   │   ├── Common/         Settings/ (.env, typed settings), Errors/, Middleware/
│   │   └── ServerInfo/     GET /
│   └── ui/               The MCP Apps build from mcp-app/ (committed)
├── ui/                   MCP App views: entries/, apps/<entry>/, shared/
├── tests/                Unit, Integration, Architecture (mirror src/)
├── docs/                 Guides (development/) and architecture decisions (adr/)
├── docker/               Dockerfile, Compose
├── global.json           Pinned .NET SDK
└── Directory.*.props     Shared build settings, central package versions
```

Calls flow one way: **Features → Services → Integrations → external APIs**. Architecture tests enforce it.

## Development

```bash
dotnet watch --project src/DotnetMcpTemplate   # hot reload; press Ctrl+R to restart after editing .env
```

Adding a tool is one class; tools are discovered automatically:

```csharp
[McpServerToolType]
[Authorize]
public sealed class InvoiceTools(IInvoiceService invoices)
{
    [McpServerTool(Name = "get_invoice", ReadOnly = true, UseStructuredContent = true)]
    [Description("Gets an invoice by number.")]
    public Task<InvoiceDto> GetInvoice(
        [Required, RegularExpression("^INV-[0-9]{6}$"), Description("Invoice number, e.g. INV-000123.")] string number,
        AppUser user,
        CancellationToken cancellationToken) =>
        invoices.GetAsync(number, user, cancellationToken);
}
```

Keep tools thin: validate input with attributes, call one service, return a DTO. Business rules go in `Services/`,
external calls in `Integrations/`. Throw `AppException.NotFound/Conflict/Rule(...)` for expected errors; the model
receives the message. See [tools, resources and prompts](docs/development/tools-resources-prompts.md).

## Testing

```bash
dotnet test                                    # unit, integration and architecture tests
dotnet test --filter "FullyQualifiedName~ToolTests"
cd ui && pnpm run typecheck                    # MCP App views
```

Integration tests start the server in memory and call it through a real MCP client, including the complete OAuth
flow against a fake identity provider. Architecture tests fail the build when a tool skips `[Authorize]` /
`[AllowAnonymous]`, calls an API client directly, or a service leaks external models.
See [testing](docs/development/testing.md).

## Docker

```bash
docker compose -f docker/docker-compose.yml up --build                   # local, uses .env
docker build -f docker/Dockerfile -t dotnetmcptemplate-image .           # image only
```

The image rebuilds the MCP Apps when `mcp-app/pnpm-lock.yaml` exists, then runs the server on `APP_PORT` over plain
HTTP. Compose also starts the Redis that holds sign-ins, on a `redis-data` volume. In production, terminate TLS at a
reverse proxy and set `APP_URL` to the public HTTPS URL.

## Documentation

| | |
| --- | --- |
| [Development guides](docs/development/README.md) | Every guide, organized by task: run, build, connect, secure, test |
| [MCP App views](mcp-app/README.md) | Layout and patterns of the `mcp-app/` project |
| [Architecture decisions](docs/README.md) | Why the code is shaped this way (ADRs) |

## Troubleshooting

| Symptom | Fix |
| --- | --- |
| Settings error at startup | The message names each variable; compare `.env` with `.env.example` |
| `AUTH_ENABLE=false` is refused | Only allowed with `APP_ENV=dev` |
| Login fails with `IDX20803: Unable to obtain configuration` | Open `OIDC_DISCOVERY_URL` in a browser: it must return JSON (note the dot in `/.well-known/`) |
| Identity provider says the redirect URI is invalid | Register `${APP_URL}/oauth/callback` exactly, not `APP_URL` alone |
| A client can't register (`invalid_redirect_uri`) | Its redirect URI is unsafe: it must be `https`, `http` on localhost, or an app scheme |
| Users must sign in again after a restart | The server lost its Redis: check the `REDIS_*` settings and `/health`, keep the same `AUTH_TOKEN_SIGNING_KEY`, and in Docker keep the `redis-data` volume |
| `.env` changes have no effect under `dotnet watch` | Settings are read at startup: press Ctrl+R in the watch terminal |
| `No suku-manifest.json in …/ui` | `cd mcp-app && pnpm install && pnpm build` |
| CI fails on "The committed build matches the source" | `cd mcp-app && pnpm build`, then commit `src/DotnetMcpTemplate/ui/` |
