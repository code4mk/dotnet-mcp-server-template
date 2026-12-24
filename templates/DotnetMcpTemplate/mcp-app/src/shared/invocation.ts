import type {
  CallToolResult,
  SukuCallToolOptions,
  SukuEventMap,
  SukuInvocation,
  SukuRuntime,
  SukuToolInput,
  SukuToolName,
  SukuUnsubscribe,
  Tool,
} from "@code4mk-dev/mcp-suku-core";

/**
 * Keeps a view's data even when the host does not say which tool opened it.
 *
 * An MCP App gets its first screenful from two separate messages. The data arrives as
 * `ui/notifications/tool-result`; the *identity* of the call — which tool, which request id — arrives in
 * `hostContext.toolInfo`, part of the `ui/initialize` result. The spec marks `toolInfo` optional, and some
 * hosts omit it: they render the view, send the result, and never name the tool.
 *
 * Suku assembles `useToolInvocation()` from both, and reports null without identity. The result is then
 * dropped on the floor, and every view falls through to its empty state — "No data was passed to this
 * view" — while the host is in fact sending the data. This module is the missing half: it buffers the
 * notifications itself and supplies the identity the view already knows, so a host that omits an optional
 * field costs the reader nothing.
 *
 * It listens on `window` rather than on the SDK's `App`, because the runtime is built for us behind
 * `virtual:suku/runtime` and the `App` is never handed out. The listener is installed when this module is
 * first imported — before anything calls `connect()` — so no notification can arrive before it.
 *
 * Remove it once the invocation survives a missing `toolInfo` upstream.
 */

/** The notifications a host sends about the call that opened this view. */
const TOOL_INPUT = "ui/notifications/tool-input";
const TOOL_INPUT_PARTIAL = "ui/notifications/tool-input-partial";
const TOOL_RESULT = "ui/notifications/tool-result";
const TOOL_CANCELLED = "ui/notifications/tool-cancelled";

interface Buffer {
  /** True once the host has said anything at all about a call; false for a view opened without one. */
  seen: boolean;
  input: Record<string, unknown> | undefined;
  partialInput: Record<string, unknown> | undefined;
  result: CallToolResult | null;
  cancelled: { reason?: string } | null;
  /** Bumped on every change, so a cached snapshot knows when it is stale. */
  version: number;
}

const buffer: Buffer = {
  seen: false,
  input: undefined,
  partialInput: undefined,
  result: null,
  cancelled: null,
  version: 0,
};

function record(method: string, params: Record<string, unknown>): void {
  switch (method) {
    case TOOL_INPUT:
      buffer.input = params["arguments"] as Record<string, unknown> | undefined;
      // Complete arguments supersede anything streamed earlier.
      buffer.partialInput = undefined;
      break;
    case TOOL_INPUT_PARTIAL:
      // A late partial after complete arguments is noise.
      if (buffer.input !== undefined) return;
      buffer.partialInput = params["arguments"] as Record<string, unknown> | undefined;
      break;
    case TOOL_RESULT:
      buffer.result = params as unknown as CallToolResult;
      break;
    case TOOL_CANCELLED:
      buffer.cancelled = params as { reason?: string };
      break;
    default:
      return;
  }

  buffer.seen = true;
  buffer.version += 1;
}

function listen(): void {
  if (typeof window === "undefined" || window.parent === window) return;

  window.addEventListener("message", (event: MessageEvent) => {
    // Same check the SDK's transport makes: only the frame we talk to may speak for the host.
    if (event.source !== window.parent) return;

    const message = event.data as { method?: unknown; params?: unknown } | null;
    if (!message || typeof message !== "object" || typeof message.method !== "string") return;
    if (message.params === null || typeof message.params !== "object") return;

    record(message.method, message.params as Record<string, unknown>);
  });
}

listen();

/**
 * The runtime, with the buffer behind it.
 *
 * `getInvocation()` prefers what the runtime assembled — a host that sends `toolInfo` carries the real tool
 * definition, which is worth more than the name alone — and falls back to the buffer when it has nothing.
 *
 * The snapshot is cached and only rebuilt when something changed: `useToolInvocation()` reads it through
 * `useSyncExternalStore`, which re-renders forever if identical state comes back as a new object.
 */
export function withBufferedInvocation(runtime: SukuRuntime, toolName: SukuToolName): SukuRuntime {
  // Named by the entry rather than described by the host. A synthesized definition is the tool's name and
  // nothing else: anything further would be invented, and a view that needs the schema should read it from
  // the host context when the host chose to send one.
  const tool: Tool = { name: toolName, inputSchema: { type: "object" } };

  let cachedVersion = -1;
  let cachedSource: SukuInvocation | null = null;
  let cached: SukuInvocation | null = null;

  const compose = (source: SukuInvocation | null): SukuInvocation | null => {
    if (source) {
      // Identity from the host, data from whichever message arrived. The result is merged rather than
      // overwritten, so a host that sends `toolInfo` but whose result the runtime missed still renders.
      return source.result !== null || buffer.result === null
        ? source
        : { ...source, result: buffer.result };
    }

    if (!buffer.seen) return null;

    return {
      tool,
      toolName,
      requestId: undefined,
      input: buffer.input,
      partialInput: buffer.partialInput,
      result: buffer.result,
      cancelled: buffer.cancelled,
    };
  };

  const current = (): SukuInvocation | null => {
    const source = runtime.getInvocation();
    if (buffer.version === cachedVersion && source === cachedSource) return cached;

    cachedVersion = buffer.version;
    cachedSource = source;
    cached = compose(source);
    return cached;
  };

  return {
    get status() {
      return runtime.status;
    },
    initialize: () => runtime.initialize(),
    dispose: () => runtime.dispose(),
    getInvocation: current,
    getHostContext: () => runtime.getHostContext(),
    getCapabilities: () => runtime.getCapabilities(),
    callTool<N extends SukuToolName>(
      name: N,
      args: SukuToolInput<N>,
      options?: SukuCallToolOptions,
    ): Promise<CallToolResult> {
      return runtime.callTool(name, args, options);
    },
    subscribe<K extends keyof SukuEventMap>(
      event: K,
      handler: (payload: SukuEventMap[K]) => void,
    ): SukuUnsubscribe {
      if (event !== "invocationchange") return runtime.subscribe(event, handler);

      // The runtime announces its own (identity-less, therefore null) invocation. Subscribers must hear
      // about ours instead, or a view would be told nothing changed on the very message that carries
      // its data.
      const notify = handler as (payload: SukuInvocation | null) => void;
      return runtime.subscribe("invocationchange", () => notify(current()));
    },
  };
}
