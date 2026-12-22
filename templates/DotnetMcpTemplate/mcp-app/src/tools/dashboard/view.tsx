import { useToolInvocation } from "@code4mk-dev/mcp-suku-react";
import type { ReactNode } from "react";

import type { DashboardSummary } from "@/contract.js";
import { Avatar, Empty, Frame, List, Pending, Pill, Progress, Section, Stat, meta, row } from "@/components";

const TONE: Record<string, "good" | "warn" | "neutral"> = {
  active: "good",
  paused: "warn",
  done: "neutral",
};

/**
 * Opened by show_dashboard, which already returned the summary.
 *
 * Everything on screen comes from that one invocation — no tool call on mount, which would ask the server
 * again for what the host just delivered. Compare the posts and users views, which do call a tool, but only
 * when the reader asks for a page that was never sent.
 */
export function Dashboard(): ReactNode {
  const invocation = useToolInvocation();
  const summary = invocation?.result?.structuredContent as DashboardSummary | undefined;

  if (!summary) return <Pending source="show_dashboard" />;
  if (summary.totalItems === 0) return <Empty>The workspace is empty.</Empty>;

  const most = Math.max(...summary.byOwner.map((entry) => entry.items));

  return (
    <Frame
      title="Workspace"
      subtitle={`${summary.totalItems} items across ${summary.owners} owners`}
    >
      <Section title="By owner">
        <List>
          {summary.byOwner.map((entry) => (
            <li className={row} key={entry.ownerUserId}>
              <span className="flex min-w-0 items-center gap-2.5">
                <Avatar name={entry.ownerName} />
                <span className="truncate font-medium">{entry.ownerName}</span>
              </span>
              <span className="flex shrink-0 items-center gap-3">
                <Progress value={entry.items / most} />
                <span className="text-muted font-mono text-[11px] tabular-nums">{entry.items}</span>
              </span>
            </li>
          ))}
        </List>
      </Section>

      <Section title="By status">
        <List>
          {summary.byStatus.map((entry) => (
            <li className={row} key={entry.status}>
              <Pill tone={TONE[entry.status] ?? "neutral"}>{entry.status}</Pill>
              <span className={`${meta} font-mono tabular-nums`}>{entry.items}</span>
            </li>
          ))}
        </List>
      </Section>

      <Section title="Totals">
        <div className="grid grid-cols-2 gap-2">
          <Stat label="Items" value={String(summary.totalItems)} />
          <Stat label="Owners" value={String(summary.owners)} hint={`Busiest has ${most}`} />
        </div>
      </Section>
    </Frame>
  );
}
