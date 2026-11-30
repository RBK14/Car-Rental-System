import { CurrencyPipe } from '@angular/common';
import { computed, inject, Injectable, LOCALE_ID, type Signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { TranslocoService } from '@jsverse/transloco';
import { CatalogService } from '@api/generated/catalog/catalog.service';
import type {
  ReservationGroup as ApiReservationGroup,
  ReservationDetailsResponse,
  ReservationHistoryItem,
  ReservationResponse,
} from '@api/generated/model';
import {
  getMyReservationCountsResource,
  getReservationResource,
  listMyReservationsResource,
} from '@api/generated/reservations/reservations.resource';
import { ReservationsService } from '@api/generated/reservations/reservations.service';
import type { HistoryEntry } from '@shared/ui/reservation/reservation-history';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { customerActions } from '@shared/util/reservations/reservation-actions';
import { catchError, firstValueFrom, forkJoin, map, of } from 'rxjs';
import type {
  AssignedCar,
  MyReservation,
  MyReservationDetails,
  ReservationGroup,
} from '../models/my-reservations';

/** The customer's reservations of one tab fit on one page of the API. */
const ALL_MINE = { page: 1, pageSize: 100, sort: '-startAt' } as const;

const API_GROUPS = {
  active: 'Active',
  history: 'History',
  cancelled: 'Cancelled',
} as const satisfies Record<ReservationGroup, ApiReservationGroup>;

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
 * "Moje rezerwacje" (`/api/reservations/mine`, CRS-11, CRS-105, CRS-112): tabs filtered and counted by the API, the
 * details with the assigned car and the history. The list has no car names, so the cards read them from the catalogue.
 */
@Injectable()
export class MyReservationsStore {
  private readonly reservations = inject(ReservationsService);
  private readonly catalog = inject(CatalogService);
  private readonly transloco = inject(TranslocoService);
  private readonly locale = inject(LOCALE_ID);
  private readonly currency = new CurrencyPipe(inject(LOCALE_ID), 'PLN');

  /** All reservations of a group, newest pickup first. */
  list(group: Signal<ReservationGroup>): DataResource<readonly MyReservation[]> {
    const resource = listMyReservationsResource(
      computed(() => ({ ...ALL_MINE, group: API_GROUPS[group()] })),
    );
    return mapResource(resource, (page) => page.items.map(toMyReservation));
  }

  counts(): DataResource<Record<ReservationGroup, number>> {
    return mapResource(getMyReservationCountsResource(), (counts) => counts);
  }

  details(id: Signal<number | undefined>): DataResource<MyReservationDetails> {
    return mapResource(getReservationResource(id), (dto) => this.toDetails(dto));
  }

  /** Cars of the listed reservations, by reservation id; a car the catalogue no longer has stays unknown (null). */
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

  private toDetails(dto: ReservationDetailsResponse): MyReservationDetails {
    return {
      ...toMyReservation(dto),
      car: {
        name: `${dto.car.make} ${dto.car.model}`,
        category: dto.car.category,
        photoUrl: dto.car.photoUrl,
      },
      history: dto.history.map((item, index) => this.toHistoryEntry(item, index)),
    };
  }

  /** The API sends the history without row ids; the position identifies an entry. */
  private toHistoryEntry(item: ReservationHistoryItem, index: number): HistoryEntry {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(`account.reservationDetails.history.${key}`, params);
    const details: string[] = [];
    if (item.newEndAt) {
      details.push(
        t('newEnd', { date: formatBusinessDate(item.newEndAt, 'd MMM y, HH:mm', this.locale) }),
      );
    }
    if (item.penaltyAmount) {
      details.push(
        t('penalty', {
          amount: this.currency.transform(item.penaltyAmount, 'PLN', 'symbol', '1.2-2'),
          reason: item.penaltyReason ?? '',
        }),
      );
    }
    return {
      id: index,
      event: item.event,
      at: item.changedAt,
      detail: details.length ? details.join(' · ') : null,
    };
  }
}
