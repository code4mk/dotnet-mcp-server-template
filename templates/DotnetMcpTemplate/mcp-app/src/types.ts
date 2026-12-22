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
 */
declare module "@code4mk-dev/mcp-suku-core" {
  interface SukuToolMap {
    show_dashboard: {
      input: Record<string, never>;
      result: DashboardSummary;
    };
    list_posts: {
      input: { ownerUserId?: number; page?: number; pageSize?: number };
      result: PagedResult<PostDto>;
    };
    list_users: {
      input: { query?: string; page?: number; pageSize?: number };
      result: PagedResult<UserDto>;
    };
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
