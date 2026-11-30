import type { PaymentFigures } from '@shared/ui/reservation/payment-summary';
import type { HistoryEntry } from '@shared/ui/reservation/reservation-history';
import type {
  CustomerReservationAction,
  ReservationStatusValue,
} from '@shared/util/reservations/reservation-actions';

/** Tabs of "Moje rezerwacje"; the API decides which statuses each one holds (`group`, CRS-112). */
export type ReservationGroup = 'active' | 'history' | 'cancelled';
export const GROUPS: ReservationGroup[] = ['active', 'history', 'cancelled'];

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

/** A reservation with its assigned car and the history of operations (`GET /api/reservations/{id}`, CRS-112). */
export interface MyReservationDetails extends MyReservation {
  readonly car: AssignedCar;
  readonly history: readonly HistoryEntry[];
}

export interface Profile {
  readonly firstName: string;
  readonly lastName: string;
  readonly email: string;
  readonly phoneNumber: string | null;
}
