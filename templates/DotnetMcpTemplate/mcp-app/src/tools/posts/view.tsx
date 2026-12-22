import { useHasHostCapability, useMcpTool, useToolInput, useToolInvocation } from "@code4mk-dev/mcp-suku-react";
import type { ReactNode } from "react";

import type { PagedResult, PostDto } from "@/contract.js";
import { Empty, Failed, Frame, List, Loading, Pending, meta, row } from "@/components";

/**
 * Opened by list_posts, and pages through the rest itself.
 *
 * The invocation carries the first page; every later page is a call the reader asked for, which is what a
 * tool call from a UI is for. Each post is also a resource, so the URI is shown — a host that can open links
 * makes it clickable, and one that cannot still gets something it can read aloud.
 */
export function Posts(): ReactNode {
  const invocation = useToolInvocation();
  const first = invocation?.result?.structuredContent as PagedResult<PostDto> | undefined;
  // list_posts binds a record parameter named `request`, so both the input it was opened with and the
  // arguments of any follow-up call live one level down. See the note in types.ts.
  const ownerUserId = (useToolInput()?.["request"] as { ownerUserId?: number } | undefined)?.ownerUserId;
  const posts = useMcpTool("list_posts");
  const canOpenLinks = useHasHostCapability("openLinks");

  const shown = posts.structured ?? first;
  if (!shown) return <Pending source="list_posts" />;

  const turn = (page: number): void =>
    void posts.call({
      request: { ...(ownerUserId === undefined ? {} : { ownerUserId }), page, pageSize: shown.pageSize },
    });

  return (
    <Frame
      title="Posts"
      subtitle={ownerUserId === undefined ? undefined : `Owner ${ownerUserId}`}
      meta={`${shown.totalCount} found`}
      actions={
        shown.totalPages > 1 ? (
          <span className="flex items-center gap-2">
            <button
              className="border-line rounded-md border px-2 py-0.5 text-[11px] disabled:opacity-40"
              disabled={shown.page <= 1 || posts.loading}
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
              disabled={!shown.hasNextPage || posts.loading}
              onClick={() => turn(shown.page + 1)}
              type="button"
            >
              Next
            </button>
          </span>
        ) : null
      }
    >
      {posts.error ? <Failed error={posts.error} /> : null}
      {posts.loading ? (
        <Loading rows={shown.items.length || 3} />
      ) : shown.items.length === 0 ? (
        <Empty>No posts here.</Empty>
      ) : (
        <List>
          {shown.items.map((post) => (
            <li className={row} key={post.id}>
              <div className="min-w-0">
                <div className="truncate font-medium">{post.title}</div>
                <div className="text-faint truncate text-[11px]">{post.body}</div>
                <div className={`${meta} mt-0.5 font-mono`}>
                  {canOpenLinks ? <a href={`posts://${post.id}`}>posts://{post.id}</a> : `posts://${post.id}`}
                </div>
              </div>
            </li>
          ))}
        </List>
      )}
    </Frame>
  );
}
