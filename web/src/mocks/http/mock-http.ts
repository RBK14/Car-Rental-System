import type { ProblemDetails } from '@api/generated/model';
import { delay, http, HttpResponse, type HttpResponseResolver } from 'msw';

/** Settings a developer can change in the browser console (`localStorage.setItem(...)`, then reload). */
export const MockSettingsKeys = {
  /** JSON object of domain → boolean overriding which API domains are mocked, e.g. `{"auth": true}`. */
  domains: 'mocks:domains',
  /** Id of the user the mocks act as when the auth domain is not mocked, e.g. `1002`. */
  userId: 'mocks:user-id',
  /** JSON object of "METHOD /path" → HTTP status forcing an error, e.g. `{"POST /api/reservations": 409}`. */
  forceErrors: 'mocks:force-errors',
  /** Response delay in ms (default 300; 0 in tests). */
  latency: 'mocks:latency',
} as const;

export function readSetting(key: string): string | null {
  try {
    return globalThis.localStorage?.getItem(key) ?? null;
  } catch {
    return null;
  }
}

function readJsonSetting<T>(key: string): T | null {
  const value = readSetting(key);
  if (!value) {
    return null;
  }
  try {
    return JSON.parse(value) as T;
  } catch {
    return null;
  }
}

const isTest =
  (globalThis as { process?: { env?: Record<string, string | undefined> } }).process?.env?.[
    'VITEST'
  ] !== undefined;

function latency(): number {
  const configured = Number(readSetting(MockSettingsKeys.latency));
  if (Number.isFinite(configured) && readSetting(MockSettingsKeys.latency) !== null) {
    return configured;
  }
  return isTest ? 0 : 300;
}

type Method = 'get' | 'post' | 'put' | 'patch' | 'delete';

/**
 * Defines a mocked endpoint with the realistic latency and the error forcing of {@link MockSettingsKeys}.
 * Paths are the API paths (`/api/reservations/:id`).
 */
export function mock(method: Method, path: string, resolver: HttpResponseResolver) {
  return http[method](path, async (info) => {
    const wait = latency();
    if (wait > 0) {
      await delay(wait);
    }

    const forced = readJsonSetting<Record<string, number>>(MockSettingsKeys.forceErrors)?.[
      `${method.toUpperCase()} ${path}`
    ];
    if (forced) {
      return problem(forced, forced === 409 ? 'Mock.ForcedConflict' : 'Mock.ForcedError');
    }

    return resolver(info);
  });
}

export function problem(status: number, code: string, detail = code) {
  const body: ProblemDetails = { status, code, detail, title: null, type: null, instance: null };
  return HttpResponse.json(body, {
    status,
    headers: { 'Content-Type': 'application/problem+json' },
  });
}

/** 400 validation problem; `fields` maps camelCase JSON paths to error codes, like the backend. */
export function validationProblem(fields: Record<string, string>) {
  const codes = Object.fromEntries(Object.entries(fields).map(([field, code]) => [field, [code]]));
  return HttpResponse.json(
    { status: 400, code: 'Validation.Failed', detail: 'Validation failed.', codes, errors: codes },
    { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

export function readJsonSettingDomains(): Record<string, boolean> {
  return readJsonSetting<Record<string, boolean>>(MockSettingsKeys.domains) ?? {};
}

/** Paging like the backend: 1-based page, default size 20, at most 100. */
export function paginate<T>(items: readonly T[], url: URL) {
  const page = Math.max(1, Number(url.searchParams.get('page') ?? 1) || 1);
  const pageSize = Math.min(100, Math.max(1, Number(url.searchParams.get('pageSize') ?? 20) || 20));
  return {
    items: items.slice((page - 1) * pageSize, page * pageSize),
    page,
    pageSize,
    totalCount: items.length,
  };
}

/**
 * Sorts by the `sort` parameter (`field,-other`) with the given key selectors; unknown fields are ignored.
 */
export function sortBy<T>(
  items: readonly T[],
  sort: string | null,
  fields: Record<string, (item: T) => string | number | Date>,
  fallback: string,
): T[] {
  const parts = (sort || fallback)
    .split(',')
    .map((part) => part.trim())
    .filter(Boolean)
    .map((part) => ({
      descending: part.startsWith('-'),
      key: fields[part.replace(/^-/, '')],
    }))
    .filter((part) => part.key !== undefined);

  return [...items].sort((a, b) => {
    for (const { descending, key } of parts) {
      const left = key!(a);
      const right = key!(b);
      const order =
        typeof left === 'string' && typeof right === 'string'
          ? left.localeCompare(right, 'pl')
          : Number(left) - Number(right);
      if (order !== 0) {
        return descending ? -order : order;
      }
    }
    return 0;
  });
}

export function parseDate(value: string | null): Date | null {
  if (!value) {
    return null;
  }
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
}

export function includesText(values: readonly (string | null)[], search: string | null): boolean {
  if (!search) {
    return true;
  }
  const needle = search.toLocaleLowerCase('pl');
  return values.some((value) => value?.toLocaleLowerCase('pl').includes(needle));
}
