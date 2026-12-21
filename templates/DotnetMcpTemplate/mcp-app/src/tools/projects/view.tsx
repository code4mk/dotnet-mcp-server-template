import { useMcpTool, useToolInvocation } from "@code4mk-dev/mcp-suku-react";
import { useState, type ReactNode } from "react";

import type { ProjectsSummary } from "@/contract.js";
import { Avatar, Empty, Failed, Frame, List, Loading, Pill, Progress, Section, Stat, row } from "@/components";

const TONE: Record<string, "good" | "warn" | "neutral"> = {
  active: "good",
  paused: "warn",
  done: "neutral",
};

/**
 * Opened by show_projects_dashboard, which already returned the summary.
 *
 * list_projects runs only when the reader picks an owner: calling a tool on mount asks the server again for
 * what the host just delivered.
 */
export function Projects(): ReactNode {
  const invocation = useToolInvocation();
  const summary = invocation?.result?.structuredContent as ProjectsSummary | undefined;
  const [owner, setOwner] = useState<number | null>(null);
  const projects = useMcpTool("list_projects");

  if (!summary) return <Empty>Open this from the projects dashboard tool.</Empty>;
  if (summary.totalProjects === 0) return <Empty>No projects yet.</Empty>;

  const most = Math.max(...summary.byOwner.map((entry) => entry.projects));

  const show = (ownerUserId: number): void => {
    setOwner(ownerUserId);
    void projects.call({ ownerUserId, page: 1, pageSize: 10 });
  };

  return (
    <Frame
      title="Projects"
      subtitle={`${summary.totalProjects} projects across ${summary.owners} owners`}
      meta={owner === null ? "Pick an owner" : undefined}
    >
      <Section title="By owner" description="Select an owner to list their projects.">
        <List>
          {summary.byOwner.map((entry) => (
            <li className={row} key={entry.ownerUserId}>
              <button
                className="flex min-w-0 items-center gap-2.5 text-left"
                onClick={() => show(entry.ownerUserId)}
                aria-pressed={owner === entry.ownerUserId}
                type="button"
              >
                <Avatar name={entry.ownerName} />
                <span className="truncate font-medium">{entry.ownerName}</span>
              </button>
              <span className="flex shrink-0 items-center gap-3">
                <Progress value={entry.projects / most} />
                <span className="text-muted font-mono text-[11px] tabular-nums">
                  {entry.projects}
                </span>
              </span>
            </li>
          ))}
        </List>
      </Section>

      {owner === null ? null : (
        <Section title="Their projects">
          {projects.error ? <Failed error={projects.error} /> : null}
          {projects.loading ? <Loading /> : null}
          {!projects.loading && projects.structured?.items.length === 0 ? (
            <Empty>No projects for this owner.</Empty>
          ) : null}
          {!projects.loading && (projects.structured?.items.length ?? 0) > 0 ? (
            <List>
              {projects.structured?.items.map((project) => (
                <li className={row} key={project.id}>
                  <div className="min-w-0">
                    <div className="truncate font-medium">{project.name}</div>
                    <div className="text-faint truncate text-[11px]">{project.description}</div>
                  </div>
                  <div className="flex shrink-0 items-center gap-2">
                    <Pill tone={project.priority === "high" ? "bad" : "info"}>{project.priority}</Pill>
                    <Pill tone={TONE[project.status] ?? "neutral"}>{project.status}</Pill>
                  </div>
                </li>
              ))}
            </List>
          ) : null}
        </Section>
      )}

      <Section title="Totals">
        <div className="grid grid-cols-2 gap-2">
          <Stat label="Projects" value={String(summary.totalProjects)} />
          <Stat label="Owners" value={String(summary.owners)} hint={`Busiest has ${most}`} />
        </div>
      </Section>
    </Frame>
  );
}
