import { useMcpTool, useToolInput, useToolInvocation } from "@code4mk-dev/mcp-suku-react";
import type { ReactNode } from "react";

import type { PagedResult, UserDto } from "@/contract.js";
import { Avatar, Empty, Failed, Frame, List, Loading, Pending, meta, row } from "@/components";

/**
 * Opened by list_users, and pages through the rest itself.
 *
 * The invocation carries page 1; every later page is a call the reader asked for, which is what a tool call
 * from a UI is for.
 */
export function Users(): ReactNode {
  const invocation = useToolInvocation();
  const first = invocation?.result?.structuredContent as PagedResult<UserDto> | undefined;
  // list_users binds a record parameter named `request`; see the note in types.ts.
  const query = String((useToolInput()?.["request"] as { query?: string } | undefined)?.query ?? "");
  const users = useMcpTool("list_users");

  const shown = users.structured ?? first;
  if (!shown) return <Pending source="list_users" />;

  const turn = (page: number): void =>
    void users.call({ request: { query, page, pageSize: shown.pageSize } });

  return (
    <Frame
      title="Users"
      subtitle={query ? `Matching “${query}”` : undefined}
      meta={`${shown.totalCount} found`}
      actions={
        shown.totalPages > 1 ? (
          <span className="flex items-center gap-2">
            <button
              className="border-line rounded-md border px-2 py-0.5 text-[11px] disabled:opacity-40"
              disabled={shown.page <= 1 || users.loading}
              onClick={() => turn(shown.page - 1)}
              type="button"
            >
              Previous
            </button>
            <span className={meta}>
              {shown.page} / {shown.totalPages}
            </span>
            <button
              className="border-line rounded-md border px-2 py-0.5 text-[11px] disabled:opacity-40"
              disabled={!shown.hasNextPage || users.loading}
              onClick={() => turn(shown.page + 1)}
              type="button"
            >
              Next
            </button>
          </span>
        ) : null
      }
    >
      {users.error ? <Failed error={users.error} /> : null}
      {users.loading ? (
        <Loading rows={shown.items.length || 3} />
      ) : shown.items.length === 0 ? (
        <Empty>No users match.</Empty>
      ) : (
        <List>
          {shown.items.map((user) => (
            <li className={row} key={user.id}>
              <div className="flex min-w-0 items-center gap-2.5">
                <Avatar name={user.name} />
                <div className="min-w-0">
                  <div className="truncate font-medium">{user.name}</div>
                  <div className="text-faint truncate text-[11px]">
                    @{user.username} · {user.email}
                  </div>
                </div>
              </div>
              {user.company ? <span className={meta}>{user.company}</span> : null}
            </li>
          ))}
        </List>
      )}
    </Frame>
  );
}
