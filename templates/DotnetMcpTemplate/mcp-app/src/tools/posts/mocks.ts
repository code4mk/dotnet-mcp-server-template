import { defineMocks } from "@code4mk-dev/mcp-suku-mock";

import "../../types.js";

export default defineMocks({
  invocation: { toolName: "list_posts", input: { ownerUserId: 1 } },
});
