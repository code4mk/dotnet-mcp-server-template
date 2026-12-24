# MCP App views

The views this server's tools open in a host, built with [Suku](https://github.com/code4mk/mcp-apps-suku).
Each tool gets its own entry, its own resource URI, and its own bundle.

```bash
pnpm install
pnpm dev
```

`pnpm dev` needs no MCP server and no host: the views render from the fixtures in `src/mocks`, and an inspector
lets you switch scenarios, edit host context and replay tool calls.

## Layout

```text
src/tools/<entry>/index.tsx   one directory per tool, one view each
src/tools/<entry>/view.tsx    what the host renders
src/tools/<entry>/mocks.ts    which tool opened it
src/contract.ts               the server's responses (mirrors Models/Responses)
src/types.ts                  tool names tied to those types
src/mocks/index.ts            fixtures and scenarios
suku.config.ts                app name, build output, Vite plugins
```

| Entry | Opened by | Reads |
| --- | --- | --- |
| `dashboard` | `show_dashboard` | `DashboardSummary` (demo workspace, no tool call) |
| `posts` | `list_posts` | `PagedResult<PostDto>`, paging through `list_posts` |
| `users` | `list_users` | `PagedResult<UserDto>`, paging through `list_users` |
| `search` | `search` | `SearchResults` |

## Commands

```bash
pnpm dev                 # dev server, fixtures, inspector
pnpm build               # build every entry into ../src/DotnetMcpTemplate/ui, then validate
pnpm preview             # serve the build as a host would see it
pnpm typecheck           # types only
npx suku entries         # entries, URIs, fixture coverage
npx suku mock check      # fixtures with no caller, calls with no fixture
```

`pnpm build` writes `../src/DotnetMcpTemplate/ui/`: one directory per entry plus `suku-manifest.json`. The
server reads that manifest, registers `ui://<app>/<entry>` for each entry and inlines the assets when a host
reads one. **Commit the build with your change** — CI fails when it is stale.

## Two things worth knowing

**The host already called the tool.** Your view opens *because* a tool ran, and its result arrives with it —
read `useToolInvocation()`. Calling the same tool again on mount is a redundant round trip and the most common
mistake. `useMcpTool()` is for what the reader asks for: a filter, a page, a refresh.

**`index.tsx` names its tool**: `mount("list_users", <Users />)`. The host sends the result as one message
and the tool's identity as another, and the spec makes the identity optional. `src/shared/invocation.ts`
buffers the result and uses the name from `mount`, so a host that omits `hostContext.toolInfo` no longer
leaves every view reporting that it was passed no data.

**Fixtures are committed source.** Never put real credentials, tokens or customer data in `src/mocks`.

Adding a view: [docs/development/mcp-apps.md](../docs/development/mcp-apps.md).
