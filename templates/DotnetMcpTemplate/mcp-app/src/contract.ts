/**
 * The server's responses, typed once.
 *
 * Every interface here mirrors a record in `src/DotnetMcpTemplate/Models/Responses`, serialized as camelCase
 * JSON. When a record changes, change it here: `src/types.ts` ties these to tool names, so a fixture that no
 * longer matches is a compile error rather than a blank panel in a host.
 */

export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
  readonly totalPages: number;
  readonly hasNextPage: boolean;
}

export interface PostDto {
  readonly id: number;
  readonly ownerUserId: number;
  readonly title: string;
  readonly body: string;
}

export interface OwnerItemCount {
  readonly ownerUserId: number;
  readonly ownerName: string;
  readonly items: number;
}

export interface StatusCount {
  readonly status: string;
  readonly items: number;
}

export interface DashboardSummary {
  readonly totalItems: number;
  readonly owners: number;
  readonly byOwner: readonly OwnerItemCount[];
  readonly byStatus: readonly StatusCount[];
}

export interface UserDto {
  readonly id: number;
  readonly name: string;
  readonly username: string;
  readonly email: string;
  readonly company: string | null;
  readonly website: string | null;
}

export interface SearchResultDto {
  readonly kind: string;
  readonly title: string;
  readonly snippet: string;
  readonly uri: string;
}

export interface SearchResults {
  readonly query: string;
  readonly results: readonly SearchResultDto[];
}
