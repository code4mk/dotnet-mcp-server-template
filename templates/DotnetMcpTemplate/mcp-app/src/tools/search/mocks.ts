import { defineMocks } from "@code4mk-dev/mcp-suku-mock";

import "../../types.js";

export default defineMocks({
  invocation: { toolName: "search", input: { query: "cache", limit: 5 } },
});
