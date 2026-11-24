import { computed, type Resource, type Signal } from '@angular/core';
import { isApiError } from './api-error';

/**
 * Read-only view of a resource whose value is mapped from a DTO to a frontend model, so pages get models and the
 * states of the request (loading, error, empty) without touching the DTOs (web/AGENTS.md: DTOs stay in data-access).
 */
export interface DataResource<T> {
  /** The mapped value; `undefined` while nothing is loaded (also during a reload after an error). */
  readonly value: Signal<T | undefined>;
  readonly isLoading: Signal<boolean>;
  /** The failure, or null. */
  readonly error: Signal<unknown>;
  /** HTTP status of the failure (0 without a connection), or null. */
  readonly errorStatus: Signal<number | null>;
  /** Error code of the failure (`Catalog.CarNotFound`), or null. */
  readonly errorCode: Signal<string | null>;
  reload(): void;
}

interface ReloadableResource<S> extends Pick<
  Resource<S>,
  'value' | 'isLoading' | 'error' | 'hasValue'
> {
  reload(): boolean | void;
}

export function mapResource<S, T>(
  resource: ReloadableResource<S | undefined>,
  map: (value: S) => T,
): DataResource<T> {
  const error = computed(() => resource.error() ?? null);
  return {
    value: computed(() => {
      if (!resource.hasValue()) {
        return undefined;
      }
      const value = resource.value();
      return value === undefined ? undefined : map(value);
    }),
    isLoading: resource.isLoading,
    error,
    errorStatus: computed(() => {
      const failure = error();
      return isApiError(failure) ? failure.status : failure ? 0 : null;
    }),
    errorCode: computed(() => {
      const failure = error();
      return isApiError(failure) ? failure.code : null;
    }),
    reload: () => void resource.reload(),
  };
}
