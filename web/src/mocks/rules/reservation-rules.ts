import type { ReservationStatus } from '@api/generated/model';
import type { CarRecord, ReservationRecord } from '../db/records';
import { quote } from './pricing';

const HOUR = 60 * 60 * 1000;

/**
 * Status sets of the backend (`Domain/ReservationStatuses`): the mocks reproduce its rules, so a screen built against
 * them behaves the same on the real API.
 */

/** Statuses that hold the car's period: no other reservation may overlap them (RB-01, RB-04). */
export const ACTIVE_STATUSES: readonly ReservationStatus[] = [
  'PendingPayment',
  'Confirmed',
  'CarIssued',
  'LateReturn',
];

/** Before the car is issued: cancelling and replacing the car are allowed (RB-08, RB-17, RB-22). */
export const BEFORE_ISSUE_STATUSES: readonly ReservationStatus[] = ['PendingPayment', 'Confirmed'];

/** Rental in progress, regardless of the term (RB-26). */
export const IN_RENTAL_STATUSES: readonly ReservationStatus[] = ['CarIssued', 'LateReturn'];

/** Tabs of "My reservations" (CRS-112). */
export const GROUP_STATUSES = {
  active: ACTIVE_STATUSES,
  history: ['Completed', 'NoShow'],
  cancelled: ['Cancelled'],
} as const satisfies Record<string, readonly ReservationStatus[]>;

/** Price of the reservation with the stored rate (RB-06, RB-07). */
export function priceOf(reservation: ReservationRecord) {
  return quote(reservation.dailyRate, reservation.startAt, reservation.endAt);
}

/** Balance = price + penalty - payments (RB-29). */
export function balanceOf(reservation: ReservationRecord): number {
  const paid = reservation.payments.reduce((sum, payment) => sum + payment.amount, 0);
  return (
    Math.round((priceOf(reservation).totalPrice + reservation.penaltyAmount - paid) * 100) / 100
  );
}

/** Blocking rental (RB-27): a late return, or an issued car past its return time that is not marked late yet. */
export function blocksCar(reservation: ReservationRecord, now: Date): boolean {
  return (
    reservation.status === 'LateReturn' ||
    (reservation.status === 'CarIssued' && reservation.endAt <= now)
  );
}

/** The blocking rental of the car, if any. */
export function blockingRentalOf(
  carId: number,
  reservations: readonly ReservationRecord[],
  now: Date,
  exceptId: number | null = null,
): ReservationRecord | undefined {
  return reservations.find(
    (reservation) =>
      reservation.id !== exceptId && reservation.carId === carId && blocksCar(reservation, now),
  );
}

/** Whether another active reservation of the car overlaps [startAt, endAt) (RB-04). */
export function hasOverlap(
  carId: number,
  reservations: readonly ReservationRecord[],
  startAt: Date,
  endAt: Date,
  exceptId: number | null = null,
): boolean {
  return reservations.some(
    (reservation) =>
      reservation.id !== exceptId &&
      reservation.carId === carId &&
      ACTIVE_STATUSES.includes(reservation.status) &&
      reservation.startAt < endAt &&
      startAt < reservation.endAt,
  );
}

/** Whether the car can be rented for the period: available, not blocked, no overlap (RB-01, RB-03, RB-27). */
export function isCarFree(
  car: CarRecord,
  reservations: readonly ReservationRecord[],
  startAt: Date,
  endAt: Date,
  now: Date,
  exceptId: number | null = null,
): boolean {
  return (
    car.status === 'Available' &&
    !blockingRentalOf(car.id, reservations, now, exceptId) &&
    !hasOverlap(car.id, reservations, startAt, endAt, exceptId)
  );
}

/** Whether the car is out on another rental (RB-26). */
export function hasRentalInProgress(
  carId: number,
  reservations: readonly ReservationRecord[],
  exceptId: number,
): boolean {
  return reservations.some(
    (reservation) =>
      reservation.id !== exceptId &&
      reservation.carId === carId &&
      IN_RENTAL_STATUSES.includes(reservation.status),
  );
}

/** End of today. The mocks use the browser's day; the backend uses the business time zone (CRS-122). */
export function endOfToday(now: Date): Date {
  const end = new Date(now);
  end.setHours(24, 0, 0, 0);
  return end;
}

export function startOfToday(now: Date): Date {
  const start = new Date(now);
  start.setHours(0, 0, 0, 0);
  return start;
}

/** Status derived from reservations (`IRentalStatus`, CRS-122). */
export type RentalStatus = 'Reserved' | 'Rented' | 'LateReturn';

export function rentalStatus(
  car: CarRecord,
  reservations: readonly ReservationRecord[],
  now: Date,
): RentalStatus | null {
  const own = reservations.filter((reservation) => reservation.carId === car.id);
  if (own.some((reservation) => blocksCar(reservation, now))) {
    return 'LateReturn';
  }
  if (own.some((reservation) => IN_RENTAL_STATUSES.includes(reservation.status))) {
    return 'Rented';
  }
  const reserved = own.some(
    (reservation) =>
      BEFORE_ISSUE_STATUSES.includes(reservation.status) &&
      reservation.startAt < endOfToday(now) &&
      reservation.endAt > now,
  );
  return reserved ? 'Reserved' : null;
}

/** Why a staff operation is refused in the current status, as the backend's domain errors. */
export function cannotCancel(reservation: ReservationRecord): boolean {
  return !BEFORE_ISSUE_STATUSES.includes(reservation.status);
}

/** RB-16: no-show at the earliest an hour after the planned start. */
export function isNoShowTooEarly(reservation: ReservationRecord, now: Date): boolean {
  return now.getTime() < reservation.startAt.getTime() + HOUR;
}
