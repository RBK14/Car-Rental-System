/** One page of a list, as every paged endpoint of the API returns it. */
export interface PageResult<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

/** Paging and sorting of a list request; `sort` is `field` or `-field` (descending), comma-separated. */
export interface PageRequest {
  readonly page: number;
  readonly pageSize: number;
  readonly sort?: string;
}

export const DEFAULT_PAGE_SIZE = 20;

/** Number of pages of a result; at least 1, so an empty list still shows "page 1 of 1". */
export function pageCount(result: Pick<PageResult<unknown>, 'pageSize' | 'totalCount'>): number {
  return Math.max(1, Math.ceil(result.totalCount / result.pageSize));
}
