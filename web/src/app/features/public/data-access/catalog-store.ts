import { computed, Injectable, type Signal } from '@angular/core';
import {
  getCatalogFiltersResource,
  getFeaturedCarsResource,
} from '@api/draft/catalog/catalog.resource';
import type { CatalogFiltersResponse, FeaturedCarResponse } from '@api/draft/model';
import { getCatalogCarResource, searchCarsResource } from '@api/generated/catalog/catalog.resource';
import type { CatalogCarDetailsResponse, CatalogCarResponse } from '@api/generated/model';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import type { PageResult } from '@shared/util/paging/page';
import type {
  CarDetails,
  CatalogCar,
  CatalogFilters,
  RentalMoments,
  SearchCriteria,
} from '../models/catalog';
import { toApiPeriod, toSearchRequest } from './search-criteria';

function toCatalogCar(dto: FeaturedCarResponse | CatalogCarResponse): CatalogCar {
  return {
    id: dto.id,
    name: `${dto.make} ${dto.model}`,
    categoryId: dto.categoryId,
    category: dto.category,
    transmission: dto.transmission,
    drivetrain: dto.drivetrain,
    fuelType: dto.fuelType,
    seats: dto.seats,
    photoUrl: dto.photoUrl,
    equipment: dto.equipment.map((item) => item.name),
    dailyRate: dto.dailyRate,
    quote: 'days' in dto ? { days: dto.days, totalPrice: dto.totalPrice } : null,
  };
}

function toCatalogFilters(dto: CatalogFiltersResponse): CatalogFilters {
  return {
    categories: dto.categories.map(({ id, name }) => ({ id, name })),
    makes: dto.makes,
    transmissions: dto.transmissions,
    drivetrains: dto.drivetrains,
    fuelTypes: dto.fuelTypes,
    minDailyRate: dto.minDailyRate,
    maxDailyRate: dto.maxDailyRate,
  };
}

function toCarDetails(dto: CatalogCarDetailsResponse): CarDetails {
  return { car: toCatalogCar(dto.car), available: dto.available };
}

/**
 * Public catalogue (CRS-104; filters and featured cars from the draft contract until CRS-108). Provided on the
 * public routes; the resources are created by the pages that need them, in their injection context.
 */
@Injectable()
export class CatalogStore {
  /** Options of the filters (draft `/api/catalog/filters`). */
  filters(): DataResource<CatalogFilters> {
    return mapResource(getCatalogFiltersResource(), toCatalogFilters);
  }

  /** Cars for the home page, priced per day (draft `/api/catalog/featured`). */
  featured(): DataResource<readonly CatalogCar[]> {
    return mapResource(getFeaturedCarsResource(), (cars) => cars.map(toCatalogCar));
  }

  /** Cars free in the period of the criteria; no request without a period. */
  search(criteria: Signal<SearchCriteria>): DataResource<PageResult<CatalogCar>> {
    const request = computed(() => toSearchRequest(criteria()));
    return mapResource(searchCarsResource(request), (page) => ({
      ...page,
      items: page.items.map(toCatalogCar),
    }));
  }

  /** A car with the price of the period and whether it is free then. */
  car(
    id: Signal<number | undefined>,
    period: Signal<RentalMoments | null>,
  ): DataResource<CarDetails> {
    const params = computed(() => {
      const value = period();
      return value ? toApiPeriod(value) : undefined;
    });
    return mapResource(getCatalogCarResource(id, params), toCarDetails);
  }
}
