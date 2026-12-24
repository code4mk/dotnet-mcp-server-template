import type { SukuRuntime, SukuToolName } from "@code4mk-dev/mcp-suku-core";
import { SukuProvider } from "@code4mk-dev/mcp-suku-react";
import { StrictMode, type ReactNode } from "react";
import { createRoot } from "react-dom/client";
import { createRuntime, isMock } from "virtual:suku/runtime";

import { withBufferedInvocation } from "./invocation.js";
import "../types.js";

/**
 * Mount a tool.
 *
 * The runtime comes from `virtual:suku/runtime`, so nothing here names a
 * transport: the same code runs on fixtures in development and on the
 * real bridge in a build.
 *
 * `tool` is the MCP name of the tool this entry renders the result of.
 * The view already knows it, and on the real bridge it is what lets the
 * entry keep its data when the host does not name the call itself — see
 * `invocation.ts`. The fixtures carry their own identity, so the mock
 * runtime is left exactly as it was built.
 */
export function mount(tool: SukuToolName, ui: ReactNode): void {
  const container = document.getElementById("root");
  if (!container) throw new Error("No #root element in the document.");

  const build = (): SukuRuntime => {
    const runtime = createRuntime();
    return isMock ? runtime : withBufferedInvocation(runtime, tool);
  };

  createRoot(container).render(
    <StrictMode>
      <SukuProvider createRuntime={build}>{ui}</SukuProvider>
    </StrictMode>,
  );
}
