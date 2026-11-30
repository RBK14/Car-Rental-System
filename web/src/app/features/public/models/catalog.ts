import type { Drivetrain, FuelType, Transmission } from '@shared/util/cars/car-enums';
import type { LocalMoment } from '@shared/util/dates/rental-period';

/** A car of the public catalogue. The price of the period is there only for a search with a period. */
export interface CatalogCar {
  readonly id: number;
  /** Make and model, e.g. "Toyota Corolla". */
  readonly name: string;
  readonly categoryId: number;
  readonly category: string;
  readonly transmission: Transmission;
  readonly drivetrain: Drivetrain;
  readonly fuelType: FuelType;
  readonly seats: number;
  readonly photoUrl: string | null;
  readonly equipment: readonly string[];
  readonly dailyRate: number;
  /** Started days of the period and the price for them, computed by the backend (RB-06). */
  readonly quote: { readonly days: number; readonly totalPrice: number } | null;
}

export interface CarDetails {
  readonly car: CatalogCar;
  /** Whether the car is free in the period. */
  readonly available: boolean;
}

export interface NamedOption {
  readonly id: number;
  readonly name: string;
}

/** Options of the search filters. */
export interface CatalogFilters {
  readonly categories: readonly NamedOption[];
  readonly makes: readonly NamedOption[];
  readonly transmissions: readonly Transmission[];
  readonly drivetrains: readonly Drivetrain[];
  readonly fuelTypes: readonly FuelType[];
  readonly minDailyRate: number;
  readonly maxDailyRate: number;
}

export const CATALOG_SORTS = ['price', '-price', 'make', 'model', '-seats'] as const;
export type CatalogSort = (typeof CATALOG_SORTS)[number];

/** Filters of the car search; null means "any". */
export interface CatalogFilterValues {
  readonly categoryId: number | null;
  readonly makeId: number | null;
  readonly transmission: Transmission | null;
  readonly drivetrain: Drivetrain | null;
  readonly fuelType: FuelType | null;
  readonly seats: number | null;
  readonly priceMin: number | null;
  readonly priceMax: number | null;
}

export const EMPTY_FILTERS: CatalogFilterValues = {
  categoryId: null,
  makeId: null,
  transmission: null,
  drivetrain: null,
  fuelType: null,
  seats: null,
  priceMin: null,
  priceMax: null,
};

/** A rental period as both moments of the search. */
export interface RentalMoments {
  readonly pickup: LocalMoment;
  readonly return: LocalMoment;
}

/** What the customer searches for: the period, the filters, the order and the page (all in the URL). */
export interface SearchCriteria extends CatalogFilterValues {
  readonly pickup: LocalMoment | null;
  readonly return: LocalMoment | null;
  readonly sort: CatalogSort;
  readonly page: number;
}
