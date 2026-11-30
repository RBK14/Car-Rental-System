import type { CarStatusName } from '@shared/ui/status/status';
import type { Drivetrain, FuelType, Transmission } from '@shared/util/cars/car-enums';

/** Statuses the staff set by hand; Reserved, Rented and LateReturn follow from reservations (CRS-111). */
export const STORED_CAR_STATUSES = ['Available', 'Unavailable', 'Retired'] as const;
export type StoredCarStatus = (typeof STORED_CAR_STATUSES)[number];

/** Usual reasons of unavailability; "Service" counts as "w serwisie" in the fleet summary (RB-11). */
export const UNAVAILABLE_REASONS = ['Service', 'Damage', 'Cleaning'] as const;

export interface FleetCar {
  readonly id: number;
  readonly registrationNumber: string;
  readonly name: string;
  readonly makeId: number;
  readonly modelId: number;
  readonly categoryId: number;
  readonly category: string;
  readonly transmission: Transmission;
  readonly drivetrain: Drivetrain;
  readonly fuelType: FuelType;
  readonly seats: number;
  readonly mileage: number;
  /** Status shown to staff: the stored one or the one that follows from reservations (CRS-111). */
  readonly status: CarStatusName;
  /** Status set by hand, the starting value of the status form. */
  readonly storedStatus: StoredCarStatus;
  readonly unavailableReason: string | null;
  readonly photoUrl: string | null;
  readonly equipmentIds: readonly number[];
}

export interface FleetFilters {
  readonly search: string | null;
  readonly status: StoredCarStatus | null;
  readonly categoryId: number | null;
  readonly makeId: number | null;
  readonly transmission: Transmission | null;
  readonly fuelType: FuelType | null;
}

export interface FleetSummary {
  readonly total: number;
  readonly available: number;
  readonly reserved: number;
  readonly rented: number;
  readonly lateReturn: number;
  readonly unavailable: number;
  readonly inService: number;
}

export interface CarInput {
  readonly registrationNumber: string;
  readonly modelId: number;
  readonly categoryId: number;
  readonly transmission: Transmission;
  readonly drivetrain: Drivetrain;
  readonly fuelType: FuelType;
  readonly seats: number;
  readonly mileage: number;
  readonly equipmentIds: readonly number[];
}

export interface Option {
  readonly id: number;
  readonly name: string;
}

/** A reservation still to come for a car, shown before the car is taken out of service. */
export interface UpcomingReservation {
  readonly id: number;
  readonly number: string;
  readonly startAt: string;
  readonly endAt: string;
  readonly customer: string;
}
