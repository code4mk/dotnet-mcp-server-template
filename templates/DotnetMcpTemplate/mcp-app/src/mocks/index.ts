import { defineMocks } from "@code4mk-dev/mcp-suku-mock";

import { dashboard, hitsFor, page, postsOf, usersMatching } from "@/data.js";
import "../types.js";

/**
 * Fixtures for development: what the server's tools would answer.
 *
 * `pnpm dev` needs neither the server nor a host, and the scenarios below are the states a view has to
 * survive — empty, slow, failing, opened on its own — which are the ones nobody remembers to design.
 *
 * Fixtures are committed source: never put a real token or real customer data in one.
 *
 * The argument shapes here must match the real tools exactly. list_posts and list_users bind a record
 * parameter named `request`, so their arguments are nested; search takes its parameters at the top level.
 * A fixture that agrees with a mistake in the view hides that mistake until the first real call.
 */
export default defineMocks({
  // The default for any entry without its own mocks.ts; each tool directory overrides it.
  invocation: { toolName: "show_dashboard", input: {} },

  host: { theme: "light", locale: "en-US" },

  tools: {
    show_dashboard: { structuredContent: dashboard() },
    list_posts: ({ request }) => ({
      structuredContent: page(postsOf(request?.ownerUserId), request?.page ?? 1, request?.pageSize ?? 10),
    }),
    list_users: ({ request }) => ({
      structuredContent: page(usersMatching(request?.query ?? ""), request?.page ?? 1, request?.pageSize ?? 10),
    }),
    search: (args) => ({
      structuredContent: { query: args.query, results: [...hitsFor(args.query, args.limit ?? 5)] },
    }),
  },

  scenarios: {
    empty: {
      tools: {
        show_dashboard: { structuredContent: { totalItems: 0, owners: 0, byOwner: [], byStatus: [] } },
        list_posts: { structuredContent: page([]) },
        list_users: { structuredContent: page([]) },
        search: { structuredContent: { query: "nothing", results: [] } },
      },
    },

    slow: { tools: { "*": { latency: 1500 } } },

    loading: { tools: { "*": { latency: "never" } } },

    failing: {
      tools: {
        "*": {
          isError: true,
          content: [{ type: "text", text: "The sample API is unavailable." }],
        },
      },
    },

    // Every tool has data, but the UI was opened on its own.
    standalone: { invocation: null },

    dark: { host: { theme: "dark" } },
  },
});
