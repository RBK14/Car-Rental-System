import { computed, inject, type Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, type Params } from '@angular/router';
import { map } from 'rxjs';
import { DEFAULT_PAGE_SIZE, parseSortParam, toSortParam, type SortState } from '../paging/page';

/** How one filter of a list is read from and written to its query param. */
export interface FilterParam<T> {
  /** Name of the query param (Polish, like the paths: `szukaj`, `status`). */
  readonly param: string;
  readonly parse: (value: string | undefined) => T;
  /** Text for the URL; null leaves the param out. */
  readonly serialize: (value: T) => string | null;
}

export type FilterParams<F> = { readonly [K in keyof F]: FilterParam<F[K]> };

export interface ListQueryConfig<F> {
  readonly filters: FilterParams<F>;
  /** Sort fields the backend accepts; any other `sort` from the URL is dropped. */
  readonly sorts: readonly string[];
  readonly defaultSort: SortState | null;
  readonly pageSize?: number;
}

/** State of a list (web/AGENTS.md: filters, sorting and paging live in the query params). */
export interface ListQuery<F> {
  readonly page: number;
  readonly pageSize: number;
  readonly sort: SortState | null;
  readonly filters: F;
}

export const PAGE_PARAM = 'strona';
export const SORT_PARAM = 'sort';

/** Free text, e.g. a search phrase; empty is null. */
export function textFilter(param: string): FilterParam<string | null> {
  return {
    param,
    parse: (value) => value?.trim() || null,
    serialize: (value) => value?.trim() || null,
  };
}

/** Positive integer id, e.g. a category; anything else is null. */
export function idFilter(param: string): FilterParam<number | null> {
  return {
    param,
    parse: (value) => {
      const number = value && /^\d+$/.test(value) ? Number(value) : NaN;
      return Number.isSafeInteger(number) && number > 0 ? number : null;
    },
    serialize: (value) => (value === null ? null : String(value)),
  };
}

/** A switch, e.g. "only with a debt": `tak` in the URL is on, anything else (or no param) is off. */
export function flagFilter(param: string): FilterParam<boolean> {
  return {
    param,
    parse: (value) => value === 'tak',
    serialize: (value) => (value ? 'tak' : null),
  };
}

/** One of the given values (an API enum); anything else is null. */
export function enumFilter<T extends string>(
  param: string,
  values: readonly T[],
): FilterParam<T | null> {
  return {
    param,
    parse: (value) => ((values as readonly string[]).includes(value ?? '') ? (value as T) : null),
    serialize: (value) => value,
  };
}

function single(value: unknown): string | undefined {
  return typeof value === 'string' ? value : Array.isArray(value) ? single(value[0]) : undefined;
}

export function parseListQuery<F>(params: Params, config: ListQueryConfig<F>): ListQuery<F> {
  const filters = {} as Record<keyof F, unknown>;
  for (const key of Object.keys(config.filters) as (keyof F)[]) {
    const filter = config.filters[key];
    filters[key] = filter.parse(single(params[filter.param]));
  }
  const page = Number(single(params[PAGE_PARAM]));
  const sort = parseSortParam(single(params[SORT_PARAM]));
  return {
    page: Number.isSafeInteger(page) && page > 0 ? page : 1,
    pageSize: config.pageSize ?? DEFAULT_PAGE_SIZE,
    sort: sort && config.sorts.includes(sort.field) ? sort : config.defaultSort,
    filters: filters as F,
  };
}

/** Query params of the state; the first page, the default order and empty filters are left out. */
export function toListQueryParams<F>(query: ListQuery<F>, config: ListQueryConfig<F>): Params {
  const params: Params = {};
  for (const key of Object.keys(config.filters) as (keyof F)[]) {
    const filter = config.filters[key];
    const value = filter.serialize(query.filters[key]);
    if (value !== null && value !== '') {
      params[filter.param] = value;
    }
  }
  if (query.page > 1) {
    params[PAGE_PARAM] = String(query.page);
  }
  const sort = toSortParam(query.sort);
  if (sort && sort !== toSortParam(config.defaultSort)) {
    params[SORT_PARAM] = sort;
  }
  return params;
}

/** Paging and sorting of the API request (`page`, `pageSize`, `sort`) of the state. */
export function toPageParams(query: ListQuery<unknown>): {
  page: number;
  pageSize: number;
  sort?: string;
} {
  const sort = toSortParam(query.sort);
  return sort
    ? { page: query.page, pageSize: query.pageSize, sort }
    : { page: query.page, pageSize: query.pageSize };
}

/** Changing a filter shows the first page again: the old page may not exist in the new results. */
export function withFilters<F>(query: ListQuery<F>, change: Partial<F>): ListQuery<F> {
  return { ...query, page: 1, filters: { ...query.filters, ...change } };
}

export interface ListQueryRef<F> {
  readonly query: Signal<ListQuery<F>>;
  setFilters(change: Partial<F>): void;
  setPage(page: number): void;
  setSort(sort: SortState | null): void;
}

/**
 * The list state of the current route, read from its query params; the setters navigate, so the address is the only
 * source of truth (back button, reload and shared links show the same list). Call in an injection context.
 */
export function injectListQuery<F>(config: ListQueryConfig<F>): ListQueryRef<F> {
  const route = inject(ActivatedRoute);
  const router = inject(Router);
  const params = toSignal(route.queryParams.pipe(map((value) => parseListQuery(value, config))), {
    initialValue: parseListQuery(route.snapshot.queryParams, config),
  });
  const query = computed(() => params(), {
    equal: (a, b) => JSON.stringify(a) === JSON.stringify(b),
  });
  const navigate = (next: ListQuery<F>) =>
    void router.navigate([], { relativeTo: route, queryParams: toListQueryParams(next, config) });

  return {
    query,
    setFilters: (change) => navigate(withFilters(query(), change)),
    setPage: (page) => navigate({ ...query(), page }),
    setSort: (sort) => navigate({ ...query(), page: 1, sort }),
  };
}
