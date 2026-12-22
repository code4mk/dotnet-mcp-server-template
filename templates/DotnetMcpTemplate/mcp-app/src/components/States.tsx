import { useSuku } from "@code4mk-dev/mcp-suku-react";
import type { ReactNode } from "react";

/** The three states every data view has, and most forget to design. */

export function Empty({ children }: { children: ReactNode }): ReactNode {
  return (
    <div className="border-line text-muted rounded-lg border border-dashed px-4 py-8 text-center text-[12px]">
      {children}
    </div>
  );
}

export function Failed({ error }: { error: Error }): ReactNode {
  return (
    <div className="border-critical/40 bg-critical/8 rounded-lg border px-3 py-2.5" role="alert">
      <p className="text-critical m-0 text-[12px] font-medium">Something went wrong</p>
      <p className="text-muted mt-1 mb-0 text-[12px]">{error.message}</p>
    </div>
  );
}

/**
 * A skeleton, not a spinner: it holds the space the content will take,
 * so the panel does not jump when the data lands.
 */
export function Loading({ rows = 3 }: { rows?: number }): ReactNode {
  return (
    <div role="status" aria-live="polite">
      <span className="sr-only">Loading…</span>
      <div className="space-y-2" aria-hidden="true">
        {Array.from({ length: rows }, (_, i) => (
          <div key={i} className="bg-sunken h-8 animate-pulse rounded-md" />
        ))}
      </div>
    </div>
  );
}

/**
 * What to show before the invocation arrives.
 *
 * A view's data comes from the tool call that opened it, and that call's result reaches the runtime
 * as a host notification — some milliseconds after the provider has already rendered its children.
 * Treating "no data yet" as "no data" is why every open used to flash an empty state at a reader who
 * had just done exactly what it told them to do.
 *
 * So the wait is a state of its own: skeleton while the runtime is still connecting, the error if it
 * failed, and only once it is ready and still has nothing does the view say so. That last message
 * states a fact and names the tool; it does not instruct, because by then the reader cannot act on it
 * anyway — the usual way to see it is a standalone preview, which is a normal thing to be in.
 *
 * Shared rather than copied into each view, so the three cannot drift apart.
 */
export function Pending({ source, rows = 3 }: { source: string; rows?: number }): ReactNode {
  const { status, error } = useSuku();

  if (status === "error") {
    return <Failed error={error ?? new Error("The connection to the host failed.")} />;
  }

  if (status !== "ready") {
    return <Loading rows={rows} />;
  }

  return <Empty>No data was passed to this view. It renders the result of {source}.</Empty>;
}
