import { computed, inject, Injectable, type Signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { getMyReservationCountsResource } from '@api/draft/reservations/reservations.resource';
import { CatalogService } from '@api/generated/catalog/catalog.service';
import type { ReservationResponse } from '@api/generated/model';
import {
  getReservationResource,
  listMyReservationsResource,
} from '@api/generated/reservations/reservations.resource';
import { ReservationsService } from '@api/generated/reservations/reservations.service';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { customerActions } from '@shared/util/reservations/reservation-actions';
import { catchError, firstValueFrom, forkJoin, map, of } from 'rxjs';
import {
  RESERVATION_GROUPS,
  type AssignedCar,
  type MyReservation,
  type ReservationGroup,
} from '../models/my-reservations';

/** The customer's reservations fit on one page of the API; the tabs split them by status group. */
const ALL_MINE = { page: 1, pageSize: 100, sort: '-startAt' } as const;

function toMyReservation(dto: ReservationResponse): MyReservation {
  return {
    id: dto.id,
    number: dto.number,
    status: dto.status,
    startAt: dto.startAt,
    endAt: dto.endAt,
    createdAt: dto.createdAt,
    carId: dto.carId,
    figures: {
      dailyRate: dto.dailyRate,
      days: dto.days,
      totalPrice: dto.totalPrice,
      penaltyAmount: dto.penaltyAmount,
      penaltyReason: null,
      balance: dto.balance,
      payments: null,
    },
    actions: customerActions(dto.status, dto.balance),
  };
}

/**
 * "Moje rezerwacje" (`/api/reservations/mine`, CRS-11, CRS-105; tab counts from the draft until CRS-112). Until
 * CRS-112 a reservation has no car name, photo or history: the car comes from the catalogue for the reservation's
 * period and the history is not shown. After regenerating the client the mapper takes the fields of the reservation.
 */
@Injectable()
export class MyReservationsStore {
  private readonly reservations = inject(ReservationsService);
  private readonly catalog = inject(CatalogService);

  /** All reservations of a group, newest pickup first. */
  list(group: Signal<ReservationGroup>): DataResource<readonly MyReservation[]> {
    const resource = listMyReservationsResource(computed(() => ALL_MINE));
    // The mapper runs in a computed, so the tab (a signal) filters the loaded list without a new request.
    return mapResource(resource, (page) => {
      const statuses: readonly string[] = RESERVATION_GROUPS[group()];
      return page.items.filter((item) => statuses.includes(item.status)).map(toMyReservation);
    });
  }

  counts(): DataResource<Record<ReservationGroup, number>> {
    return mapResource(getMyReservationCountsResource(), (counts) => counts);
  }

  details(id: Signal<number | undefined>): DataResource<MyReservation> {
    return mapResource(getReservationResource(id), toMyReservation);
  }

  /** Cars of the reservations, by reservation id; a car the catalogue no longer has stays unknown (null). */
  cars(reservations: Signal<readonly MyReservation[] | undefined>) {
    return rxResource({
      params: () => reservations(),
      stream: ({ params }) =>
        params.length === 0
          ? of(new Map<number, AssignedCar | null>())
          : forkJoin(
              params.map((reservation) =>
                this.catalog
                  .getCatalogCar(reservation.carId, {
                    from: reservation.startAt,
                    to: reservation.endAt,
                  })
                  .pipe(
                    map(({ car }): AssignedCar | null => ({
                      name: `${car.make} ${car.model}`,
                      category: car.category,
                      photoUrl: car.photoUrl,
                    })),
                    catchError(() => of(null)),
                    map((car) => [reservation.id, car] as const),
                  ),
              ),
            ).pipe(map((entries) => new Map(entries))),
    });
  }

  /** Cancels before the car is issued; the test payment is not refunded (RB-22, RB-23). */
  async cancel(id: number): Promise<void> {
    await firstValueFrom(this.reservations.cancelReservation(id));
  }
}
