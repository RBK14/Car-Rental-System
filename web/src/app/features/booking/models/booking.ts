import type { Transmission } from '@shared/util/cars/car-enums';
import type { ReservationStatusValue } from '@shared/util/reservations/reservation-actions';

/** The car being booked, with the price of the period computed by the backend (RB-06). */
export interface BookingCar {
  readonly id: number;
  readonly name: string;
  readonly category: string;
  readonly transmission: Transmission;
  readonly photoUrl: string | null;
  readonly dailyRate: number;
  readonly days: number;
  readonly totalPrice: number;
  readonly available: boolean;
}

export interface BookingReservation {
  readonly id: number;
  readonly number: string;
  readonly status: ReservationStatusValue;
  readonly startAt: string;
  readonly endAt: string;
  /** What is still to pay: the first payment, or a top-up after a penalty (RB-29). */
  readonly balance: number;
}
