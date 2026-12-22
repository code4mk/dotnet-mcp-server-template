import { defineMocks } from "@code4mk-dev/mcp-suku-mock";

import "../../types.js";

export default defineMocks({
  invocation: { toolName: "list_posts", input: { request: { ownerUserId: 1 } } },
});
