import type { HistoryEntry } from '@shared/ui/reservation/reservation-history';
import type { PaymentFigures } from '@shared/ui/reservation/payment-summary';
import type { FuelType, Transmission } from '@shared/util/cars/car-enums';
import type {
  ReservationStatusValue,
  StaffReservationAction,
} from '@shared/util/reservations/reservation-actions';

export const RESERVATION_STATUSES = [
  'PendingPayment',
  'Confirmed',
  'CarIssued',
  'LateReturn',
  'Completed',
  'Cancelled',
  'NoShow',
] as const satisfies readonly ReservationStatusValue[];

export interface ReservationCustomer {
  readonly id: number;
  readonly fullName: string;
  readonly email: string;
  readonly phoneNumber: string | null;
}

export interface ReservationCar {
  readonly id: number;
  readonly name: string;
  readonly registrationNumber: string;
  readonly category: string;
  readonly transmission: Transmission;
}

export interface StaffReservation {
  readonly id: number;
  readonly number: string;
  readonly status: ReservationStatusValue;
  readonly startAt: string;
  readonly endAt: string;
  readonly totalPrice: number;
  readonly penaltyAmount: number;
  readonly balance: number;
  readonly createdAt: string;
  readonly customer: ReservationCustomer;
  readonly car: ReservationCar;
}

export interface HandoverRecord {
  readonly id: number;
  readonly kind: 'Issue' | 'Return';
  readonly occurredAt: string;
  readonly mileage: number;
  readonly energyLevel: number;
  readonly note: string | null;
}

export interface StaffReservationDetails extends StaffReservation {
  readonly notes: string | null;
  readonly car: ReservationCar & { readonly mileage: number };
  readonly figures: PaymentFigures;
  readonly handovers: readonly HandoverRecord[];
  readonly history: readonly HistoryEntry[];
  readonly actions: readonly StaffReservationAction[];
}

/** Views of the reservation list: all, cars to issue and cars to take back (sidebar). */
export type ReservationView = 'all' | 'issues' | 'returns';

export interface ReservationFilters {
  readonly search: string | null;
  readonly status: ReservationStatusValue | null;
  /** Business dates (`yyyy-MM-dd`) of the term filter. */
  readonly from: string | null;
  readonly to: string | null;
}

export type ReservationCounts = Readonly<Record<ReservationStatusValue | 'all', number>> & {
  readonly toIssue: number;
  readonly toReturn: number;
};

export interface ReplacementCar {
  readonly id: number;
  readonly name: string;
  readonly registrationNumber: string;
  readonly category: string;
  readonly transmission: Transmission;
  readonly fuelType: FuelType;
  readonly seats: number;
  readonly mileage: number;
  readonly photoUrl: string | null;
}

export type ConflictKind = 'BlockingRental' | 'CarUnavailable' | 'CarRetired';

export interface ReservationConflict {
  readonly reservation: StaffReservation;
  readonly kind: ConflictKind;
  readonly blockingNumber: string | null;
  readonly unavailableReason: string | null;
}

export interface DashboardSection {
  readonly count: number;
  readonly items: readonly StaffReservation[];
}

export interface Dashboard {
  readonly pickups: DashboardSection;
  readonly returns: DashboardSection;
  readonly activeRentals: DashboardSection;
  readonly lateReturns: DashboardSection;
  readonly pendingPayments: DashboardSection;
  readonly outstandingBalances: DashboardSection;
  readonly conflicts: { readonly count: number; readonly items: readonly ReservationConflict[] };
  readonly fleet: {
    readonly total: number;
    readonly available: number;
    readonly reserved: number;
    readonly rented: number;
    readonly lateReturn: number;
    readonly unavailable: number;
    readonly inService: number;
  };
}

export interface HandoverInput {
  readonly mileage: number;
  readonly energyLevel: number;
  readonly note: string | null;
}

export interface ExtendInput {
  readonly endAt: string;
  readonly penaltyAmount: number | null;
  readonly penaltyReason: string | null;
}

export interface Customer {
  readonly id: number;
  readonly fullName: string;
  readonly email: string;
  readonly phoneNumber: string | null;
}

/** A row of the customer list with the reservation figures (CRS-113) and the debt (RB-30, CRS-118). */
export interface CustomerListItem extends Customer {
  readonly reservationCount: number;
  readonly lastReservationAt: string | null;
  readonly outstandingBalance: number;
}

export interface CustomerFilters {
  readonly search: string | null;
  /** Only customers with a debt: a positive balance of a reservation whose car was issued (RB-30). */
  readonly hasBalance: boolean;
}

export interface CustomerDetails extends Customer {
  readonly reservations: readonly {
    readonly id: number;
    readonly number: string;
    readonly status: ReservationStatusValue;
    readonly startAt: string;
    readonly endAt: string;
    readonly totalPrice: number;
  }[];
}
