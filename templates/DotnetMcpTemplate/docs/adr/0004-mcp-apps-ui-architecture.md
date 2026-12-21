# ADR-0004: MCP Apps UI architecture

| Status | Accepted |
| --- | --- |

## Decision

MCP App views live in `mcp-app/`, a [Suku](https://github.com/code4mk/mcp-apps-suku) project: React + Vite +
Tailwind on the MCP Apps SDK 2.x.

- **One directory per tool** (`src/tools/<entry>/`), each building into its own directory under
  `src/DotnetMcpTemplate/ui/` alongside `suku-manifest.json`, which records every entry's resource URI and its
  assets in load order.
- **The server inlines.** `Core/Mcp/Apps/UiBundles.cs` reads the manifest at startup, registers one resource per
  entry, and replaces each asset reference with the file's contents when the resource is read.
- **The contract is typed once.** `src/contract.ts` mirrors `Models/Responses`, and `src/types.ts` ties those
  types to tool names, so a fixture or a `callTool` that drifts from the server fails to compile.
- **Fixtures, not a sandbox build.** `src/mocks/` feeds `pnpm dev` with no server and no host, through the same
  runtime interface the real bridge implements, and never ships in a build.
- **The build is committed.** The server runs without Node; CI rebuilds and fails on a diff.

## Why

- Hosts load one document into a sandboxed iframe. Suku builds separate entries and leaves the single-document
  step to the server, which is where the resource is served from anyway.
- Views call tools themselves (paging, drill-down) through the host with the user's token, so the same auth and
  scope rules apply as for the model, and the model isn't needed for every click.
- C# and TypeScript types drift silently; one declared tool map turns drift into a compile error rather than a
  blank panel in a host.
- Designing against fixtures without a server, host or login is the fastest loop for UI work, and the scenarios
  (`empty`, `slow`, `failing`, `standalone`, `dark`) are the states that otherwise go undesigned.

## Consequences

- Each entry carries its own React and MCP client. Shared chunks would couple entries the protocol treats as
  unrelated, so the duplication is deliberate; keep dependencies lean as views grow.
- A C# response change needs the matching `src/contract.ts` change and a rebuilt, committed build.
- Tools a view opens must return structured content (`UseStructuredContent = true`) as an object, not an array.
- The entry list is read at startup: a new entry needs a restart, not just a rebuild.
