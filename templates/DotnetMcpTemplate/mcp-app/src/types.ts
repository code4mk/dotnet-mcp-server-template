import type { AssertToolsTyped } from "@code4mk-dev/mcp-suku-core";

import type {
  DashboardSummary,
  PagedResult,
  PostDto,
  SearchResults,
  UserDto,
} from "./contract.js";

/**
 * Declaring the server's tools makes fixtures and `callTool` type-safe.
 *
 * A fixture whose shape drifts from the declared result is a compile error here, rather than a surprise the
 * first time the UI runs against the real server. The names are the tools' MCP names, from Features/Tools.
 *
 * `input` mirrors the C# METHOD SIGNATURE, record wrapper included — not the fields of the request record.
 * MCP names every argument after the parameter it binds to, so `ListPosts(ListPostsRequest request, ...)`
 * is called with `{"request": {...}}`, while `Search(string query, int limit)` takes those two at the top
 * level. Flattening a wrapped tool here type-checks and renders fine against the dev fixtures, then fails
 * against the real server with "request is required", because nothing in this file is checked against C#.
 */
declare module "@code4mk-dev/mcp-suku-core" {
  interface SukuToolMap {
    show_dashboard: {
      input: Record<string, never>;
      result: DashboardSummary;
    };
    // Wrapped: PostTools.ListPosts takes a ListPostsRequest parameter named `request`.
    list_posts: {
      input: { request?: { ownerUserId?: number; page?: number; pageSize?: number } };
      result: PagedResult<PostDto>;
    };
    // Wrapped: UserTools.ListUsers takes a ListUsersRequest parameter named `request`.
    list_users: {
      input: { request?: { query?: string; page?: number; pageSize?: number } };
      result: PagedResult<UserDto>;
    };
    // Flat: SearchTools.Search takes query and limit as separate parameters.
    search: {
      input: { query: string; limit?: number };
      result: SearchResults;
    };
  }
}

/**
 * Proves the declarations above actually took effect.
 *
 * A misspelled key — `output` instead of `result` — is not an error on its own: the entry simply fails to
 * match and every result silently becomes `unknown`. This line fails to compile if that happens.
 *
 * Add every new tool to this union as well as to the map. A tool missing here is not an error either: it is
 * simply unchecked, which is the failure this whole file exists to prevent.
 */
type _ToolsAreTyped = AssertToolsTyped<
  "show_dashboard" | "list_posts" | "list_users" | "search"
>;
const _toolsAreTyped: _ToolsAreTyped = true;
void _toolsAreTyped;

export {};
