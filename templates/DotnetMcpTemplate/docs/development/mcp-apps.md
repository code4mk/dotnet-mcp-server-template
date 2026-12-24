# MCP Apps

MCP Apps let a tool show an interactive UI in the conversation. Three parts:

1. **Build**: `mcp-app/` is a [Suku](https://github.com/code4mk/mcp-apps-suku) project, one directory per tool
   under `src/tools/`. `pnpm build` writes `src/DotnetMcpTemplate/ui/`: a directory per entry plus
   `suku-manifest.json`, which names each entry's resource URI and its assets in load order.
2. **Resources**: `Core/Mcp/Apps/UiBundles.cs` reads the manifest at startup and registers one resource per
   entry at the URI the manifest gives it (`ui://<app>/<entry>`), with MIME type `text/html;profile=mcp-app`.
   Each asset is inlined into the document when it is read, because a host loads one document into a sandboxed
   iframe; documents are cached outside dev. `MCP_UI_DIR` overrides the folder.
3. **Tool link**: `[McpAppUi(ResourceUri = "ui://<app>/<entry>")]` on the tool. The SDK's `WithMcpApps()` adds
   the `_meta.ui.resourceUri` and advertises the extension. Return structured content
   (`UseStructuredContent = true`), and an object rather than an array.

Clients without MCP Apps support still get the tool's normal result. When the UI has not been built, the server
starts with no `ui://` resources and reading one says: `No suku-manifest.json in .../ui. Run "pnpm install &&
pnpm build" in mcp-app/.`

Resource `_meta.ui` options (CSP domains, borders) go in `UiAppResources.From`, which sets them for every entry.

## The views

`mcp-app/` is React + Vite + Tailwind on `@code4mk-dev/mcp-suku-react`. One directory per tool in
`src/tools/<entry>/`: `index.tsx` mounts, `view.tsx` renders, `mocks.ts` says which tool opened it. The
server's responses are typed once in `src/contract.ts` (mirroring `Models/Responses`) and tied to tool names in
`src/types.ts`, so a fixture that drifts from the server is a compile error.

| Entry | Opened by | Reads |
| --- | --- | --- |
| `dashboard` | `show_dashboard` | `DashboardSummary` (demo workspace, no tool call) |
| `posts` | `list_posts` | `PagedResult<PostDto>`, paging through `list_posts` |
| `users` | `list_users` | `PagedResult<UserDto>`, paging through `list_users` |
| `search` | `search` | `SearchResults` |

- **The tool already ran.** `useToolInvocation()` carries its result; calling the same tool on mount is a
  wasted round trip and a visible flash of empty state. Call a tool when the reader does something.
- **`index.tsx` names the tool it renders**: `mount("list_users", <Users />)`. The host splits a call in
  two — the result arrives as a notification, the tool's identity in `hostContext.toolInfo` — and `toolInfo`
  is optional in the spec. Hosts that leave it out used to make every view fall through to "No data was
  passed to this view" while the data was sitting in the notification. `src/shared/invocation.ts` buffers
  the notifications and supplies the name from here, so the view no longer depends on an optional field.
- `useMcpTool("<name>")` makes those calls. They go through the host with the user's token, so auth and scope
  policies apply as usual, and a failure shows its message in the view rather than an endless spinner.
- `pnpm dev` renders every view from the fixtures in `src/mocks/` with no server and no host, and an inspector
  switches scenarios (`empty`, `slow`, `failing`, `standalone`, `dark`).
- `pnpm build` rebuilds the committed output in `src/DotnetMcpTemplate/ui/`. CI fails if it is out of date, so
  commit it with the UI change.

## Adding a view

1. `mcp-app/src/tools/<entry>/index.tsx` and `view.tsx` (copy an existing pair). The directory name is the
   entry id, and `ui://<app>/<entry>` is its resource URI. `index.tsx` passes the opening tool's MCP name to
   `mount`; it is checked against `SukuToolMap`, so a typo is a compile error.
2. Declare the tool in `src/types.ts`, in both the `SukuToolMap` and the `AssertToolsTyped` union, and add
   its fixture to `src/mocks/index.ts`. A tool missing from the union still compiles; it just stops being
   type-checked, which is the one failure that file exists to prevent.

   **The `input` type mirrors the C# method signature, request record included.** MCP names every argument
   after the parameter it binds to, so `ListPosts(ListPostsRequest request, ...)` is called with
   `{ request: { ownerUserId, page, pageSize } }`, while `Search(string query, int limit)` takes `query` and
   `limit` at the top level. Nothing checks `types.ts` against the C#: declare a wrapped tool flat and it
   type-checks, renders correctly in `pnpm dev` against the fixtures, and then fails against the real server
   with `request is required`. If you change a fixture to match a view, check the C# signature first — a
   fixture that agrees with the mistake hides it.
3. Put `[McpAppUi(ResourceUri = "ui://<app>/<entry>")]` on the tool that opens it. Carrying a UI does not
   change authorization: scope the tool exactly as you would any other, as `list_posts` does with
   `[Authorize(Policy = Policies.PostsRead)]`.
4. `pnpm build`, and commit `src/DotnetMcpTemplate/ui/` with your change.

The resource itself needs no C# change: it comes from the manifest.

### A known limit: UI resources carry no policy

`ui://` resources are registered from the build manifest by `UiAppResources.From`, not from a
`[McpServerResourceType]` class, so there is nowhere to hang an `[Authorize]` attribute and they are visible
to every signed-in caller. Scoping a tool therefore does not scope its view.

`list_posts` shows the asymmetry. A caller holding only `mcp:tools` does not see the tool, but still sees
`ui://mcp-app/posts` in `resources/list` and can read it — verified, not assumed. Nothing leaks: the bundle
is markup and JavaScript, the post data only ever arrives as the tool's result, and with the tool hidden the
view renders its empty state ("No data was passed to this view").

It is still backwards. The `demo://{id}` resource exists precisely so that `search` never returns a hit the
caller cannot read, and this inverts that principle: the caller is shown a view it can never fill. Worth
knowing before you scope a tool that carries a UI. If you need the view hidden too, register it from a
resource class of your own instead of from the manifest.
