import { useHasHostCapability, useToolInvocation } from "@code4mk-dev/mcp-suku-react";
import type { ReactNode } from "react";

import type { SearchResults } from "@/contract.js";
import { Empty, Frame, List, Pill, meta, row } from "@/components";

/** Opened by search, which already returned the hits. Each one names a resource the host can read. */
export function Search(): ReactNode {
  const invocation = useToolInvocation();
  const found = invocation?.result?.structuredContent as SearchResults | undefined;
  const canOpenLinks = useHasHostCapability("openLinks");

  if (!found) return <Empty>Open this from the search tool.</Empty>;
  if (found.results.length === 0) return <Empty>Nothing matches “{found.query}”.</Empty>;

  return (
    <Frame
      title="Search"
      subtitle={`“${found.query}”`}
      meta={`${found.results.length} result${found.results.length === 1 ? "" : "s"}`}
    >
      <List>
        {found.results.map((hit) => (
          <li className={row} key={hit.uri}>
            <div className="min-w-0">
              <div className="truncate font-medium">{hit.title}</div>
              <div className="text-faint truncate text-[11px]">{hit.snippet}</div>
              {/* A host that cannot open links still needs the URI, so it is shown rather than hidden. */}
              <div className={`${meta} mt-0.5 font-mono`}>
                {canOpenLinks ? <a href={hit.uri}>{hit.uri}</a> : hit.uri}
              </div>
            </div>
            <Pill tone="info">{hit.kind}</Pill>
          </li>
        ))}
      </List>
    </Frame>
  );
}
