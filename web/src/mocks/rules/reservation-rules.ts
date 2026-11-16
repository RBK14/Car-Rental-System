import type {
  CarOperationalStatus,
  ReservationAction,
  ReservationGroup,
  ReservationStatus,
} from '@api/draft/model';
import type { CarRecord, ReservationRecord } from '../db/records';
import { quote } from './pricing';

const HOUR = 60 * 60 * 1000;

/** Statuses that hold the car's period: no other reservation may overlap them (RB-01, RB-04). */
export const BLOCKING_STATUSES: readonly ReservationStatus[] = [
  'PendingPayment',
  'Confirmed',
  'CarIssued',
  'LateReturn',
];

/** Active rental of the car: issued or late (RB-26). */
export const RENTAL_STATUSES: readonly ReservationStatus[] = ['CarIssued', 'LateReturn'];

/** Tabs of "My reservations" (CRS-112). */
export const GROUP_STATUSES: Readonly<Record<ReservationGroup, readonly ReservationStatus[]>> = {
  Active: BLOCKING_STATUSES,
  History: ['Completed', 'NoShow'],
  Cancelled: ['Cancelled'],
};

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

/** End of the period a reservation blocks; a late car blocks until it is back. */
function blockedUntil(reservation: ReservationRecord, now: Date): Date {
  return reservation.status === 'LateReturn' && now > reservation.endAt ? now : reservation.endAt;
}

/** Whether another reservation of the car overlaps [startAt, endAt). */
export function hasOverlap(
  carId: number,
  reservations: readonly ReservationRecord[],
  startAt: Date,
  endAt: Date,
  now: Date,
  exceptId: number | null = null,
): boolean {
  return reservations.some(
    (reservation) =>
      reservation.id !== exceptId &&
      reservation.carId === carId &&
      BLOCKING_STATUSES.includes(reservation.status) &&
      reservation.startAt < endAt &&
      startAt < blockedUntil(reservation, now),
  );
}

/** Whether the car can be rented for the period: available, not retired, no overlap (RB-01, RB-03). */
export function isCarFree(
  car: CarRecord,
  reservations: readonly ReservationRecord[],
  startAt: Date,
  endAt: Date,
  now: Date,
  exceptId: number | null = null,
): boolean {
  return (
    car.status === 'Available' && !hasOverlap(car.id, reservations, startAt, endAt, now, exceptId)
  );
}

/** Whether the car is out on another rental (RB-26). */
export function hasActiveRental(
  carId: number,
  reservations: readonly ReservationRecord[],
  exceptId: number,
): boolean {
  return reservations.some(
    (reservation) =>
      reservation.id !== exceptId &&
      reservation.carId === carId &&
      RENTAL_STATUSES.includes(reservation.status),
  );
}

/** Status of the car derived from its stored status and its current reservation (CRS-111). */
export function operationalStatus(
  car: CarRecord,
  reservations: readonly ReservationRecord[],
  now: Date,
): CarOperationalStatus {
  if (car.status !== 'Available') {
    return car.status;
  }

  const rental = reservations.find(
    (reservation) => reservation.carId === car.id && RENTAL_STATUSES.includes(reservation.status),
  );
  if (rental) {
    return rental.status === 'LateReturn' ? 'LateReturn' : 'Rented';
  }

  const reserved = reservations.some(
    (reservation) =>
      reservation.carId === car.id &&
      ['PendingPayment', 'Confirmed'].includes(reservation.status) &&
      reservation.startAt <= now &&
      now < reservation.endAt,
  );
  return reserved ? 'Reserved' : 'Available';
}

/** Actions a customer may take on an own reservation (RB-08, RB-14, RB-29). */
export function customerActions(reservation: ReservationRecord): ReservationAction[] {
  const actions: ReservationAction[] = [];
  const payable = !['Cancelled', 'NoShow'].includes(reservation.status);
  if (payable && balanceOf(reservation) > 0) {
    actions.push('Pay');
  }
  if (['PendingPayment', 'Confirmed'].includes(reservation.status)) {
    actions.push('Cancel');
  }
  return actions;
}

/** Actions staff may take on a reservation (RB-09, RB-10, RB-16, RB-17, RB-22, RB-31). */
export function staffActions(reservation: ReservationRecord, now: Date): ReservationAction[] {
  switch (reservation.status) {
    case 'PendingPayment':
      return ['Cancel', 'ReplaceCar', 'EditNotes'];
    case 'Confirmed': {
      const actions: ReservationAction[] = ['Issue', 'Cancel', 'ReplaceCar'];
      if (now.getTime() >= reservation.startAt.getTime() + HOUR) {
        actions.push('MarkNoShow');
      }
      return [...actions, 'EditNotes'];
    }
    case 'CarIssued':
      return reservation.endAt < now
        ? ['Return', 'MarkLate', 'EditNotes']
        : ['Return', 'EditNotes'];
    case 'LateReturn':
      return ['Return', 'Extend', 'EditNotes'];
    default:
      return ['EditNotes'];
  }
}
