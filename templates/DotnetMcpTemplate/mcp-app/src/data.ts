/**
 * The dataset the fixtures answer from.
 *
 * It stands in for the sample API the server calls, so `pnpm dev` shows the same shapes a host will show
 * with the server running. In a real project these are written by hand against the records in
 * Models/Responses, and that is the point: they are the contract, visible and committed.
 *
 * **Fixtures are committed source.** Every name and address below is invented.
 */

import type {
  OwnerProjectCount,
  PagedResult,
  ProjectDto,
  ProjectsSummary,
  SearchResultDto,
  UserDto,
} from "./contract.js";

export const USERS: readonly UserDto[] = [
  { id: 1, name: "Ren Okafor", username: "ren", email: "ren@example.com", company: "Northwind", website: "ren.example.com" },
  { id: 2, name: "Kai Lindgren", username: "kai", email: "kai@example.com", company: "Northwind", website: null },
  { id: 3, name: "Wren Castellan", username: "wren", email: "wren@example.com", company: "Fathom Labs", website: "wren.example.com" },
  { id: 4, name: "Ira Halvorsen", username: "ira", email: "ira@example.com", company: "Fathom Labs", website: null },
  { id: 5, name: "Noor Abadi", username: "noor", email: "noor@example.com", company: "Cirrus", website: "noor.example.com" },
];

export const PROJECTS: readonly ProjectDto[] = [
  { id: 1, name: "Atlas", description: "Workspace search rebuild.", ownerUserId: 1, priority: "high", status: "active" },
  { id: 2, name: "Borealis", description: "Billing export pipeline.", ownerUserId: 2, priority: "medium", status: "paused" },
  { id: 3, name: "Cirrus", description: "Edge cache for public reads.", ownerUserId: 1, priority: "low", status: "done" },
  { id: 4, name: "Dunlin", description: "Audit log retention.", ownerUserId: 3, priority: "medium", status: "active" },
  { id: 5, name: "Ember", description: "Onboarding checklist.", ownerUserId: 4, priority: "high", status: "active" },
  { id: 6, name: "Fathom", description: "Usage metering.", ownerUserId: 1, priority: "low", status: "paused" },
  { id: 7, name: "Gallant", description: "Single sign-on for partners.", ownerUserId: 5, priority: "high", status: "active" },
  { id: 8, name: "Hollow", description: "Legacy importer removal.", ownerUserId: 3, priority: "low", status: "done" },
];

const nameOf = (ownerUserId: number): string =>
  USERS.find((user) => user.id === ownerUserId)?.name ?? `User ${ownerUserId}`;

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

export function projectsSummary(): ProjectsSummary {
  const counts = new Map<number, OwnerProjectCount>();
  for (const project of PROJECTS) {
    const current = counts.get(project.ownerUserId);
    counts.set(project.ownerUserId, {
      ownerUserId: project.ownerUserId,
      ownerName: nameOf(project.ownerUserId),
      projects: (current?.projects ?? 0) + 1,
    });
  }

  const byOwner = [...counts.values()].sort((a, b) => b.projects - a.projects);
  return { totalProjects: PROJECTS.length, owners: byOwner.length, byOwner };
}

export const projectsOf = (ownerUserId?: number): readonly ProjectDto[] =>
  ownerUserId === undefined ? PROJECTS : PROJECTS.filter((project) => project.ownerUserId === ownerUserId);

export function usersMatching(query: string): readonly UserDto[] {
  const needle = query.trim().toLowerCase();
  if (!needle) return USERS;
  return USERS.filter((user) =>
    [user.name, user.username, user.email].some((field) => field.toLowerCase().includes(needle)),
  );
}

export function hitsFor(query: string, limit = 5): readonly SearchResultDto[] {
  const needle = query.trim().toLowerCase();
  const matches = PROJECTS.filter(
    (project) =>
      !needle ||
      project.name.toLowerCase().includes(needle) ||
      project.description.toLowerCase().includes(needle),
  );

  return matches.slice(0, limit).map((project) => ({
    kind: "project",
    title: project.name,
    snippet: project.description,
    uri: `projects://${project.id}`,
  }));
}
