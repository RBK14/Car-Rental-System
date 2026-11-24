import type { PaymentFigures } from '@shared/ui/reservation/payment-summary';
import type {
  CustomerReservationAction,
  ReservationStatusValue,
} from '@shared/util/reservations/reservation-actions';

/** Tabs of "Moje rezerwacje" and the statuses in each. */
export const RESERVATION_GROUPS = {
  active: ['PendingPayment', 'Confirmed', 'CarIssued', 'LateReturn'],
  history: ['Completed', 'NoShow'],
  cancelled: ['Cancelled'],
} as const satisfies Record<string, readonly ReservationStatusValue[]>;

export type ReservationGroup = keyof typeof RESERVATION_GROUPS;
export const GROUPS = Object.keys(RESERVATION_GROUPS) as ReservationGroup[];

/** The car assigned to a reservation; it may differ from the chosen one after a replacement (RB-28). */
export interface AssignedCar {
  readonly name: string;
  readonly category: string;
  readonly photoUrl: string | null;
}

export interface MyReservation {
  readonly id: number;
  readonly number: string;
  readonly status: ReservationStatusValue;
  readonly startAt: string;
  readonly endAt: string;
  readonly createdAt: string;
  readonly carId: number;
  readonly figures: PaymentFigures;
  readonly actions: readonly CustomerReservationAction[];
}

export interface Profile {
  readonly firstName: string;
  readonly lastName: string;
  readonly email: string;
  readonly phoneNumber: string | null;
}
