import type {
  CarStatus,
  Drivetrain,
  FuelType,
  HandoverKind,
  ReservationEvent,
  ReservationStatus,
  Transmission,
} from '@api/draft/model';

/** Rows of the in-memory database; shaped like the backend's tables, not like API responses. */

export type MockRole = 'Customer' | 'Staff' | 'Admin';

export interface UserRecord {
  id: number;
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  phoneNumber: string | null;
  roles: MockRole[];
  isLocked: boolean;
}

export interface CategoryRecord {
  id: number;
  name: string;
  dailyRate: number;
}

export interface MakeRecord {
  id: number;
  name: string;
}

export interface ModelRecord {
  id: number;
  makeId: number;
  name: string;
}

export interface EquipmentRecord {
  id: number;
  name: string;
}

export interface CarRecord {
  id: number;
  registrationNumber: string;
  modelId: number;
  categoryId: number;
  transmission: Transmission;
  drivetrain: Drivetrain;
  fuelType: FuelType;
  seats: number;
  mileage: number;
  status: CarStatus;
  unavailableReason: string | null;
  photoUrl: string | null;
  equipmentIds: number[];
  version: number;
}

export interface CarStatusHistoryRecord {
  carId: number;
  fromStatus: CarStatus;
  toStatus: CarStatus;
  reason: string | null;
  changedBy: number;
  changedAt: Date;
}

export interface HandoverRecord {
  kind: HandoverKind;
  occurredAt: Date;
  mileage: number;
  energyLevel: number;
  note: string | null;
  performedBy: number;
}

/** One operation on a reservation (reservation_history); fields of other events stay null. */
export interface HistoryRecord {
  event: ReservationEvent;
  fromStatus: ReservationStatus | null;
  toStatus: ReservationStatus | null;
  changedAt: Date;
  changedBy: number;
  oldCarId: number | null;
  newCarId: number | null;
  oldEndAt: Date | null;
  newEndAt: Date | null;
  penaltyAmount: number | null;
  penaltyReason: string | null;
  note: string | null;
}

export interface PaymentRecord {
  amount: number;
  paidAt: Date;
}

export interface ReservationRecord {
  id: number;
  number: string;
  customerId: number;
  carId: number;
  startAt: Date;
  endAt: Date;
  /** Rate stored at creation (RB-07); days and total price are derived like the generated columns. */
  dailyRate: number;
  penaltyAmount: number;
  penaltyReason: string | null;
  status: ReservationStatus;
  notes: string | null;
  createdAt: Date;
  payments: PaymentRecord[];
  handovers: HandoverRecord[];
  history: HistoryRecord[];
  version: number;
}

/** A history row with every event-specific field empty. */
export function historyEntry(
  entry: Pick<HistoryRecord, 'event' | 'changedAt' | 'changedBy'> & Partial<HistoryRecord>,
): HistoryRecord {
  return {
    fromStatus: null,
    toStatus: null,
    oldCarId: null,
    newCarId: null,
    oldEndAt: null,
    newEndAt: null,
    penaltyAmount: null,
    penaltyReason: null,
    note: null,
    ...entry,
  };
}
