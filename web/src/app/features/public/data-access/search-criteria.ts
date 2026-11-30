import type { Params } from '@angular/router';
import type { SearchCarsParams } from '@api/generated/model';
import { isDrivetrain, isFuelType, isTransmission } from '@shared/util/cars/car-enums';
import { parseUrlMoment, toBusinessIso, toUrlMoment } from '@shared/util/dates/rental-period';
import {
  CATALOG_SORTS,
  type CatalogSort,
  type RentalMoments,
  type SearchCriteria,
} from '../models/catalog';

/** Names of the query params of the search, in Polish like the paths (web/AGENTS.md). */
export const SearchParams = {
  pickup: 'od',
  return: 'do',
  categoryId: 'kategoria',
  makeId: 'marka',
  transmission: 'skrzynia',
  drivetrain: 'naped',
  fuelType: 'paliwo',
  seats: 'miejsca',
  priceMin: 'cenaMin',
  priceMax: 'cenaMax',
  sort: 'sort',
  page: 'strona',
} as const;

export const DEFAULT_SORT: CatalogSort = 'price';

/** Results per page: three rows of the grid of the design. */
export const CATALOG_PAGE_SIZE = 9;

function positiveInt(value: unknown): number | null {
  const number = typeof value === 'string' && /^\d+$/.test(value) ? Number(value) : NaN;
  return Number.isSafeInteger(number) && number > 0 ? number : null;
}

function text(value: unknown): string | null {
  return typeof value === 'string' ? value : null;
}

/** Criteria of the URL; invalid values are ignored, so a hand-edited address still works. */
export function parseSearchCriteria(params: Params): SearchCriteria {
  const sort = text(params[SearchParams.sort]);
  const transmission: unknown = params[SearchParams.transmission];
  const drivetrain: unknown = params[SearchParams.drivetrain];
  const fuelType: unknown = params[SearchParams.fuelType];
  return {
    pickup: parseUrlMoment(text(params[SearchParams.pickup])),
    return: parseUrlMoment(text(params[SearchParams.return])),
    categoryId: positiveInt(params[SearchParams.categoryId]),
    makeId: positiveInt(params[SearchParams.makeId]),
    transmission: isTransmission(transmission) ? transmission : null,
    drivetrain: isDrivetrain(drivetrain) ? drivetrain : null,
    fuelType: isFuelType(fuelType) ? fuelType : null,
    seats: positiveInt(params[SearchParams.seats]),
    priceMin: positiveInt(params[SearchParams.priceMin]),
    priceMax: positiveInt(params[SearchParams.priceMax]),
    sort: (CATALOG_SORTS as readonly (string | null)[]).includes(sort)
      ? (sort as CatalogSort)
      : DEFAULT_SORT,
    page: positiveInt(params[SearchParams.page]) ?? 1,
  };
}

/** Query params of the criteria; defaults and empty filters are left out to keep the address short. */
export function toQueryParams(criteria: Partial<SearchCriteria>): Params {
  const params: Params = {};
  const set = (name: string, value: string | number | null | undefined) => {
    if (value !== null && value !== undefined && value !== '') {
      params[name] = String(value);
    }
  };
  set(SearchParams.pickup, criteria.pickup ? toUrlMoment(criteria.pickup) : null);
  set(SearchParams.return, criteria.return ? toUrlMoment(criteria.return) : null);
  set(SearchParams.categoryId, criteria.categoryId);
  set(SearchParams.makeId, criteria.makeId);
  set(SearchParams.transmission, criteria.transmission);
  set(SearchParams.drivetrain, criteria.drivetrain);
  set(SearchParams.fuelType, criteria.fuelType);
  set(SearchParams.seats, criteria.seats);
  set(SearchParams.priceMin, criteria.priceMin);
  set(SearchParams.priceMax, criteria.priceMax);
  set(SearchParams.sort, criteria.sort === DEFAULT_SORT ? null : criteria.sort);
  set(SearchParams.page, criteria.page === 1 ? null : criteria.page);
  return params;
}

/** The period of the criteria when both moments are given. */
export function periodOf(
  criteria: Pick<SearchCriteria, 'pickup' | 'return'>,
): RentalMoments | null {
  return criteria.pickup && criteria.return
    ? { pickup: criteria.pickup, return: criteria.return }
    : null;
}

/** Query params of the period alone, e.g. for the link from the results to the car details. */
export function periodQueryParams(period: RentalMoments): Record<string, string> {
  return {
    [SearchParams.pickup]: toUrlMoment(period.pickup),
    [SearchParams.return]: toUrlMoment(period.return),
  };
}

/** API period (ISO with the business offset) of the moments. */
export function toApiPeriod(period: RentalMoments): { from: string; to: string } {
  return { from: toBusinessIso(period.pickup)!, to: toBusinessIso(period.return)! };
}

/** Request of the search, or undefined (no request) without a period: the API requires one. */
export function toSearchRequest(criteria: SearchCriteria): SearchCarsParams | undefined {
  const period = periodOf(criteria);
  if (!period) {
    return undefined;
  }
  return {
    ...toApiPeriod(period),
    page: criteria.page,
    pageSize: CATALOG_PAGE_SIZE,
    sort: criteria.sort,
    categoryId: criteria.categoryId ?? undefined,
    makeId: criteria.makeId ?? undefined,
    transmission: criteria.transmission ?? undefined,
    drivetrain: criteria.drivetrain ?? undefined,
    fuelType: criteria.fuelType ?? undefined,
    seats: criteria.seats ?? undefined,
    priceMin: criteria.priceMin ?? undefined,
    priceMax: criteria.priceMax ?? undefined,
  };
}
