import { computed, inject, Injectable, type Signal } from '@angular/core';
import { getFleetSummaryResource } from '@api/draft/fleet/fleet.resource';
import { CarsService } from '@api/generated/cars/cars.service';
import { getCarResource, listCarsResource } from '@api/generated/cars/cars.resource';
import { listCategoryLookupResource } from '@api/generated/categories/categories.resource';
import {
  listEquipmentResource,
  listMakesResource,
  listModelsResource,
} from '@api/generated/fleet/fleet.resource';
import type { CarResponse, IFormFile } from '@api/generated/model';
import { listCarUpcomingReservationsResource } from '@api/generated/reservations/reservations.resource';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { toPageParams, type ListQuery } from '@shared/util/list/list-query';
import type { PageResult } from '@shared/util/paging/page';
import { firstValueFrom } from 'rxjs';
import type {
  CarInput,
  FleetCar,
  FleetFilters,
  FleetSummary,
  Option,
  StoredCarStatus,
  UpcomingReservation,
} from '../models/fleet';

function toFleetCar(dto: CarResponse): FleetCar {
  return {
    id: dto.id,
    registrationNumber: dto.registrationNumber,
    name: `${dto.make} ${dto.model}`,
    makeId: dto.makeId,
    modelId: dto.modelId,
    categoryId: dto.categoryId,
    category: dto.category,
    transmission: dto.transmission,
    drivetrain: dto.drivetrain,
    fuelType: dto.fuelType,
    seats: dto.seats,
    mileage: dto.mileage,
    status: dto.status,
    unavailableReason: dto.unavailableReason,
    photoUrl: dto.photoUrl,
    equipmentIds: dto.equipment.map((item) => item.id),
  };
}

const toOptions = (items: readonly Option[]): readonly Option[] =>
  items.map(({ id, name }) => ({ id, name }));

/**
 * The fleet for staff (`/api/staff/cars`, CRS-109): list, car, saving, status and photo, with the dictionaries of the
 * form. The summary tiles come from the draft contract until CRS-111.
 */
@Injectable()
export class FleetStore {
  private readonly cars = inject(CarsService);

  list(query: Signal<ListQuery<FleetFilters>>): DataResource<PageResult<FleetCar>> {
    const params = computed(() => {
      const { filters, ...paging } = query();
      return {
        ...toPageParams({ ...paging, filters }),
        search: filters.search ?? undefined,
        status: filters.status ?? undefined,
        categoryId: filters.categoryId ?? undefined,
        makeId: filters.makeId ?? undefined,
        transmission: filters.transmission ?? undefined,
        fuelType: filters.fuelType ?? undefined,
      };
    });
    return mapResource(listCarsResource(params), (page) => ({
      ...page,
      items: page.items.map(toFleetCar),
    }));
  }

  summary(): DataResource<FleetSummary> {
    return mapResource(getFleetSummaryResource(), (summary) => summary);
  }

  car(id: Signal<number | undefined>): DataResource<FleetCar> {
    return mapResource(getCarResource(id), toFleetCar);
  }

  /** Reservations still to come for the car, to warn before it is taken out of service (CRS-122). */
  upcoming(id: Signal<number | undefined>): DataResource<readonly UpcomingReservation[]> {
    return mapResource(listCarUpcomingReservationsResource(id), (items) =>
      items.map((item) => ({
        id: item.id,
        number: item.number,
        startAt: item.startAt,
        endAt: item.endAt,
        customer: `${item.customer.firstName} ${item.customer.lastName}`,
      })),
    );
  }

  categories(): DataResource<readonly Option[]> {
    return mapResource(listCategoryLookupResource(), toOptions);
  }

  makes(): DataResource<readonly Option[]> {
    return mapResource(listMakesResource(), toOptions);
  }

  models(makeId: Signal<number | null>): DataResource<readonly Option[]> {
    const params = computed(() => {
      const id = makeId();
      return id === null ? undefined : { makeId: id };
    });
    return mapResource(listModelsResource(params), toOptions);
  }

  equipment(): DataResource<readonly Option[]> {
    return mapResource(listEquipmentResource(), toOptions);
  }

  async create(input: CarInput): Promise<number> {
    const car = await firstValueFrom(
      this.cars.createCar({ ...input, equipmentIds: [...input.equipmentIds] }),
    );
    return car.id;
  }

  async update(id: number, input: CarInput): Promise<void> {
    await firstValueFrom(
      this.cars.updateCar(id, { ...input, equipmentIds: [...input.equipmentIds] }),
    );
  }

  /** Available, Unavailable with a reason (RB-11) or Retired. */
  async changeStatus(id: number, status: StoredCarStatus, reason: string | null): Promise<void> {
    await firstValueFrom(this.cars.changeCarStatus(id, { status, reason }));
  }

  /** JPEG, PNG or WebP up to 5 MB; the backend checks both (`Fleet.UnsupportedPhotoType`, `Fleet.PhotoTooLarge`). */
  async uploadPhoto(id: number, file: File): Promise<void> {
    // The generated type of a multipart file is a placeholder for the browser's File.
    await firstValueFrom(this.cars.uploadCarPhoto(id, { file: file as unknown as IFormFile }));
  }
}
