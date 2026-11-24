import { computed, inject, Injectable, type Signal } from '@angular/core';
import { getCatalogCarResource } from '@api/generated/catalog/catalog.resource';
import type { ReservationResponse } from '@api/generated/model';
import { getReservationResource } from '@api/generated/reservations/reservations.resource';
import { ReservationsService } from '@api/generated/reservations/reservations.service';
import type { RentalPeriod } from '@shared/util/dates/rental-period';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { firstValueFrom } from 'rxjs';
import type { BookingCar, BookingReservation } from '../models/booking';

function toReservation(dto: ReservationResponse): BookingReservation {
  return {
    id: dto.id,
    number: dto.number,
    status: dto.status,
    startAt: dto.startAt,
    endAt: dto.endAt,
    balance: dto.balance,
  };
}

/**
 * The booking process (`/rezerwacja`): the car with the price of the period from the catalogue (CRS-104), creating
 * the reservation and the test payment (CRS-11, CRS-105). Provided on the booking routes.
 */
@Injectable()
export class BookingStore {
  private readonly reservations = inject(ReservationsService);

  /** The chosen car with the price the backend computes for the period (RB-06) and whether it is free then. */
  car(
    id: Signal<number | undefined>,
    period: Signal<RentalPeriod | null>,
  ): DataResource<BookingCar> {
    return mapResource(
      getCatalogCarResource(
        id,
        computed(() => period() ?? undefined),
      ),
      ({ car, available }) => ({
        id: car.id,
        name: `${car.make} ${car.model}`,
        category: car.category,
        transmission: car.transmission,
        photoUrl: car.photoUrl,
        dailyRate: car.dailyRate,
        days: car.days,
        totalPrice: car.totalPrice,
        available,
      }),
    );
  }

  reservation(id: Signal<number | undefined>): DataResource<BookingReservation> {
    return mapResource(getReservationResource(id), toReservation);
  }

  /** Creates the reservation (status "Oczekuje na płatność", RB-08) and returns its id. */
  async create(carId: number, period: RentalPeriod): Promise<number> {
    const reservation = await firstValueFrom(
      this.reservations.createReservation({
        carId,
        startAt: period.from,
        endAt: period.to,
        acceptTerms: true,
      }),
    );
    return reservation.id;
  }

  /**
   * Pays the balance with the test payment (RB-20, RB-21). Repeating it is safe: with nothing due the backend answers
   * 200 without a new payment (WN-10).
   */
  async pay(id: number): Promise<BookingReservation> {
    return toReservation(await firstValueFrom(this.reservations.payReservation(id)));
  }
}
