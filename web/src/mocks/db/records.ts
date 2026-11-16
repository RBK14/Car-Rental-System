import type {
  CarStatus,
  DriverDetails,
  Drivetrain,
  FuelType,
  HandoverKind,
  ReservationEvent,
  ReservationStatus,
  Transmission,
} from '@api/draft/model';

/** Rows of the in-memory database; shaped like the backend's domain model, not like API responses. */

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
  description: string | null;
  dailyRate: number;
  deposit: number | null;
  isActive: boolean;
  version: number;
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

export interface HistoryRecord {
  event: ReservationEvent;
  fromStatus: ReservationStatus | null;
  toStatus: ReservationStatus | null;
  changedAt: Date;
  changedBy: number;
  note: string | null;
}

export interface ReservationRecord {
  id: number;
  number: string;
  customerId: number;
  carId: number;
  startAt: Date;
  endAt: Date;
  dailyRate: number;
  days: number;
  totalPrice: number;
  status: ReservationStatus;
  driver: DriverDetails | null;
  notes: string | null;
  createdAt: Date;
  payment: { amount: number; paidAt: Date; idempotencyKey: string } | null;
  handovers: HandoverRecord[];
  history: HistoryRecord[];
  version: number;
}
