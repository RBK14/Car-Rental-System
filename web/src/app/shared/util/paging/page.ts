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

/** Sorting of a list by one field. */
export interface SortState {
  readonly field: string;
  readonly direction: 'asc' | 'desc';
}

/** The API's `sort` parameter (`field` or `-field`) for a sort state. */
export function toSortParam(sort: SortState | null): string | undefined {
  return sort ? `${sort.direction === 'desc' ? '-' : ''}${sort.field}` : undefined;
}

/** Sort state from the API's `sort` parameter (the first field only). */
export function parseSortParam(sort: string | null | undefined): SortState | null {
  const first = sort?.split(',')[0]?.trim();
  if (!first) {
    return null;
  }
  return first.startsWith('-')
    ? { field: first.slice(1), direction: 'desc' }
    : { field: first, direction: 'asc' };
}
