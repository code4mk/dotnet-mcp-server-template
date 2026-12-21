import { defineMocks } from "@code4mk-dev/mcp-suku-mock";

import "../../types.js";

/** Scoped to this entry, merged over src/mocks/index.ts: the tool that would have opened it. */
export default defineMocks({
  invocation: { toolName: "show_projects_dashboard", input: {} },
});
