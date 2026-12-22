/**
 * The dataset the fixtures answer from.
 *
 * It stands in for what the server returns, so `pnpm dev` shows the same shapes a host will show with the
 * server running. In a real project these are written by hand against the records in Models/Responses, and
 * that is the point: they are the contract, visible and committed.
 *
 * Two datasets, because the server has two sources. `POSTS` stands in for the sample HTTP API that
 * `list_posts` and `list_users` call. `ITEMS` mirrors `Services/Demo/DemoData.cs` — keep the two in step, or
 * `pnpm dev` will show a workspace the running server does not have.
 *
 * **Fixtures are committed source.** Every name and address below is invented.
 */

import type {
  DashboardSummary,
  OwnerItemCount,
  PagedResult,
  PostDto,
  SearchResultDto,
  StatusCount,
  UserDto,
} from "./contract.js";

export const USERS: readonly UserDto[] = [
  { id: 1, name: "Ren Okafor", username: "ren", email: "ren@example.com", company: "Northwind", website: "ren.example.com" },
  { id: 2, name: "Kai Lindgren", username: "kai", email: "kai@example.com", company: "Northwind", website: null },
  { id: 3, name: "Wren Castellan", username: "wren", email: "wren@example.com", company: "Fathom Labs", website: "wren.example.com" },
  { id: 4, name: "Ira Halvorsen", username: "ira", email: "ira@example.com", company: "Fathom Labs", website: null },
  { id: 5, name: "Noor Abadi", username: "noor", email: "noor@example.com", company: "Cirrus", website: "noor.example.com" },
];

/** Stands in for the sample API's posts. */
export const POSTS: readonly PostDto[] = [
  { id: 1, ownerUserId: 1, title: "Workspace search rebuild", body: "Replace the index and re-rank results by recency." },
  { id: 2, ownerUserId: 1, title: "Billing export pipeline", body: "Nightly export of invoices to the warehouse." },
  { id: 3, ownerUserId: 1, title: "Usage metering", body: "Count billable events per account, hourly." },
  { id: 4, ownerUserId: 2, title: "Edge cache for public reads", body: "Serve anonymous traffic from the edge." },
  { id: 5, ownerUserId: 2, title: "Audit log retention", body: "Two years of entries in cold storage." },
  { id: 6, ownerUserId: 3, title: "Onboarding checklist", body: "Nine steps become four." },
  { id: 7, ownerUserId: 3, title: "Legacy importer removal", body: "Delete the 2019 importer and its tests." },
  { id: 8, ownerUserId: 4, title: "Single sign-on for partners", body: "SAML for the three largest partners." },
  { id: 9, ownerUserId: 5, title: "Data export", body: "Let an account export everything it owns as JSON." },
];

/** Mirrors Services/Demo/DemoData.cs. The demo workspace has no external dependency on either side. */
export const ITEMS = [
  { id: 1, ownerUserId: 1, ownerName: "Ren Okafor", title: "Billing rewrite", summary: "Replace the invoicing service and migrate open balances.", status: "active" },
  { id: 2, ownerUserId: 1, ownerName: "Ren Okafor", title: "Search relevance", summary: "Tune ranking so recent documents score higher.", status: "active" },
  { id: 3, ownerUserId: 1, ownerName: "Ren Okafor", title: "Audit log retention", summary: "Keep two years of audit entries in cold storage.", status: "done" },
  { id: 4, ownerUserId: 2, ownerName: "Kai Lindgren", title: "Edge cache", summary: "Cache public reads at the edge and measure the hit rate.", status: "active" },
  { id: 5, ownerUserId: 2, ownerName: "Kai Lindgren", title: "Onboarding flow", summary: "Cut the sign-up steps from nine to four.", status: "paused" },
  { id: 6, ownerUserId: 3, ownerName: "Wren Castellan", title: "Mobile offline mode", summary: "Queue writes locally and reconcile on reconnect.", status: "active" },
  { id: 7, ownerUserId: 3, ownerName: "Wren Castellan", title: "Design tokens", summary: "One source of truth for colour, spacing and type.", status: "done" },
  { id: 8, ownerUserId: 4, ownerName: "Ira Halvorsen", title: "Incident runbooks", summary: "Write runbooks for the five most frequent alerts.", status: "paused" },
  { id: 9, ownerUserId: 5, ownerName: "Noor Abadi", title: "Data export", summary: "Let an account export everything it owns as JSON.", status: "active" },
] as const;

export function page<T>(all: readonly T[], pageNumber = 1, pageSize = 10): PagedResult<T> {
  const totalPages = pageSize <= 0 ? 0 : Math.ceil(all.length / pageSize);
  return {
    items: all.slice((pageNumber - 1) * pageSize, pageNumber * pageSize),
    page: pageNumber,
    pageSize,
    totalCount: all.length,
    totalPages,
    hasNextPage: pageNumber < totalPages,
  };
}

export function dashboard(): DashboardSummary {
  const owners = new Map<number, OwnerItemCount>();
  for (const item of ITEMS) {
    const current = owners.get(item.ownerUserId);
    owners.set(item.ownerUserId, {
      ownerUserId: item.ownerUserId,
      ownerName: item.ownerName,
      items: (current?.items ?? 0) + 1,
    });
  }

  const statuses = new Map<string, StatusCount>();
  for (const item of ITEMS) {
    const current = statuses.get(item.status);
    statuses.set(item.status, { status: item.status, items: (current?.items ?? 0) + 1 });
  }

  const byOwner = [...owners.values()].sort((a, b) => b.items - a.items);
  const byStatus = [...statuses.values()].sort((a, b) => b.items - a.items);
  return { totalItems: ITEMS.length, owners: byOwner.length, byOwner, byStatus };
}

export const postsOf = (ownerUserId?: number): readonly PostDto[] =>
  ownerUserId === undefined ? POSTS : POSTS.filter((post) => post.ownerUserId === ownerUserId);

export function usersMatching(query: string): readonly UserDto[] {
  const needle = query.trim().toLowerCase();
  if (!needle) return USERS;
  return USERS.filter((user) =>
    [user.name, user.username, user.email].some((field) => field.toLowerCase().includes(needle)),
  );
}

export function hitsFor(query: string, limit = 5): readonly SearchResultDto[] {
  const needle = query.trim().toLowerCase();
  const matches = ITEMS.filter(
    (item) =>
      !needle ||
      item.title.toLowerCase().includes(needle) ||
      item.summary.toLowerCase().includes(needle),
  );

  // demo:// and not posts://: search reads the demo workspace, and DemoResources serves it to anyone who
  // can run the search. A hit pointing at a resource the caller cannot read is worse than no hit.
  return matches.slice(0, limit).map((item) => ({
    kind: "item",
    title: item.title,
    snippet: item.summary,
    uri: `demo://${item.id}`,
  }));
}
