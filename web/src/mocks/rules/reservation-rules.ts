import type { CarOperationalStatus, ReservationAction, ReservationStatus } from '@api/draft/model';
import type { CarRecord, ReservationRecord } from '../db/records';

/** Statuses that hold the car's period: no other reservation may overlap them (RB-01, RB-04). */
export const BLOCKING_STATUSES: readonly ReservationStatus[] = [
  'PendingPayment',
  'Confirmed',
  'CarIssued',
  'LateReturn',
];

export const ACTIVE_STATUSES: readonly ReservationStatus[] = BLOCKING_STATUSES;

export const FINAL_STATUSES: readonly ReservationStatus[] = ['Completed', 'Cancelled', 'NoShow'];

/** End of the period a reservation blocks; an overdue car blocks until it is back. */
function blockedUntil(reservation: ReservationRecord, now: Date): Date {
  return reservation.status === 'LateReturn' && now > reservation.endAt ? now : reservation.endAt;
}

/** Whether the car can be rented for the period: available and with no overlapping reservation (RB-01, RB-03). */
export function isCarFree(
  car: CarRecord,
  reservations: readonly ReservationRecord[],
  startAt: Date,
  endAt: Date,
  now: Date,
): boolean {
  return (
    car.status === 'Available' &&
    !reservations.some(
      (reservation) =>
        reservation.carId === car.id &&
        BLOCKING_STATUSES.includes(reservation.status) &&
        reservation.startAt < endAt &&
        startAt < blockedUntil(reservation, now),
    )
  );
}

/** Status of the car derived from its own status and its current reservation. */
export function operationalStatus(
  car: CarRecord,
  reservations: readonly ReservationRecord[],
  now: Date,
): CarOperationalStatus {
  if (car.status !== 'Available') {
    return car.status;
  }

  const current = reservations.find(
    (reservation) =>
      reservation.carId === car.id &&
      BLOCKING_STATUSES.includes(reservation.status) &&
      reservation.startAt <= now &&
      now < blockedUntil(reservation, now),
  );

  switch (current?.status) {
    case 'CarIssued':
      return 'Rented';
    case 'LateReturn':
      return 'LateReturn';
    case 'PendingPayment':
    case 'Confirmed':
      return 'Reserved';
    default:
      return 'Available';
  }
}

/** Actions a customer may take on an own reservation (RB-08, RB-14). */
export function customerActions(reservation: ReservationRecord): ReservationAction[] {
  switch (reservation.status) {
    case 'PendingPayment':
      return ['Pay', 'Cancel'];
    case 'Confirmed':
      return ['Cancel'];
    default:
      return [];
  }
}

/** Actions staff may take on a reservation (RB-09, RB-10, RB-16, RB-17, RB-22). */
export function staffActions(reservation: ReservationRecord, now: Date): ReservationAction[] {
  switch (reservation.status) {
    case 'PendingPayment':
      return ['Cancel', 'EditNotes'];
    case 'Confirmed':
      return reservation.startAt <= now
        ? ['Issue', 'Cancel', 'MarkNoShow', 'EditNotes']
        : ['Issue', 'Cancel', 'EditNotes'];
    case 'CarIssued':
      return reservation.endAt < now
        ? ['Return', 'MarkLateReturn', 'EditNotes']
        : ['Return', 'EditNotes'];
    case 'LateReturn':
      return ['Return', 'EditNotes'];
    default:
      return ['EditNotes'];
  }
}
