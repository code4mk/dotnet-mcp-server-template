import { defineMocks } from "@code4mk-dev/mcp-suku-mock";

import { hitsFor, page, projectsOf, projectsSummary, usersMatching } from "@/data.js";
import "../types.js";

/**
 * Fixtures for development: what the server's tools would answer.
 *
 * `pnpm dev` needs neither the server nor a host, and the scenarios below are the states a view has to
 * survive — empty, slow, failing, opened on its own — which are the ones nobody remembers to design.
 *
 * Fixtures are committed source: never put a real token or real customer data in one.
 */
export default defineMocks({
  // The default for any entry without its own mocks.ts; each tool directory overrides it.
  invocation: { toolName: "show_projects_dashboard", input: {} },

  host: { theme: "light", locale: "en-US" },

  tools: {
    show_projects_dashboard: { structuredContent: projectsSummary() },
    list_projects: (args) => ({
      structuredContent: page(projectsOf(args.ownerUserId), args.page ?? 1, args.pageSize ?? 10),
    }),
    search_users: (args) => ({
      structuredContent: page(usersMatching(args.query), args.page ?? 1, args.pageSize ?? 10),
    }),
    search: (args) => ({
      structuredContent: { query: args.query, results: [...hitsFor(args.query, args.limit ?? 5)] },
    }),
  },

  scenarios: {
    empty: {
      tools: {
        show_projects_dashboard: { structuredContent: { totalProjects: 0, owners: 0, byOwner: [] } },
        list_projects: { structuredContent: page([]) },
        search_users: { structuredContent: page([]) },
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
