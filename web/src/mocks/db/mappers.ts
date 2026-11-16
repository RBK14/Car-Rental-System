import type {
  CarSummary,
  CatalogCarItem,
  CustomerSummary,
  FleetCarDetails,
  FleetCarItem,
  ReservationDetails,
  ReservationHistoryEntry,
  ReservationListItem,
  StaffCarSummary,
  StaffReservationDetails,
  StaffReservationListItem,
} from '@api/draft/model';
import { quote } from '../rules/pricing';
import { customerActions, operationalStatus, staffActions } from '../rules/reservation-rules';
import type { MockDb } from './mock-db';
import type { CarRecord, HistoryRecord, ReservationRecord, UserRecord } from './records';

/** Converts database rows into API responses of the draft contract. */

export function fullName(user: UserRecord | undefined): string {
  return user ? `${user.firstName} ${user.lastName}` : 'System';
}

function carNames(db: MockDb, car: CarRecord) {
  const model = db.models.find((item) => item.id === car.modelId)!;
  const make = db.makes.find((item) => item.id === model.makeId)!;
  const category = db.categories.find((item) => item.id === car.categoryId)!;
  return { model, make, category };
}

export function toCatalogCarItem(
  db: MockDb,
  car: CarRecord,
  period: { startAt: Date; endAt: Date } | null,
): CatalogCarItem {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    make: make.name,
    model: model.name,
    categoryId: category.id,
    categoryName: category.name,
    transmission: car.transmission,
    drivetrain: car.drivetrain,
    fuelType: car.fuelType,
    seats: car.seats,
    photoUrl: car.photoUrl,
    dailyRate: category.dailyRate,
    quote: period ? quote(category.dailyRate, period.startAt, period.endAt) : null,
  };
}

export function toCarSummary(db: MockDb, car: CarRecord): CarSummary {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    make: make.name,
    model: model.name,
    categoryName: category.name,
    transmission: car.transmission,
    drivetrain: car.drivetrain,
    fuelType: car.fuelType,
    seats: car.seats,
    photoUrl: car.photoUrl,
  };
}

function toStaffCarSummary(db: MockDb, car: CarRecord): StaffCarSummary {
  return { ...toCarSummary(db, car), registrationNumber: car.registrationNumber };
}

function toCustomerSummary(user: UserRecord): CustomerSummary {
  return {
    id: user.id,
    firstName: user.firstName,
    lastName: user.lastName,
    email: user.email,
    phoneNumber: user.phoneNumber,
  };
}

function toHistoryEntry(
  db: MockDb,
  entry: HistoryRecord,
  forStaff: boolean,
): ReservationHistoryEntry {
  return {
    event: entry.event,
    fromStatus: entry.fromStatus,
    toStatus: entry.toStatus,
    changedAt: entry.changedAt.toISOString(),
    changedBy: forStaff ? fullName(db.users.find((user) => user.id === entry.changedBy)) : null,
    note: entry.note,
  };
}

function carOf(db: MockDb, reservation: ReservationRecord): CarRecord {
  return db.cars.find((car) => car.id === reservation.carId)!;
}

function customerOf(db: MockDb, reservation: ReservationRecord): UserRecord {
  return db.users.find((user) => user.id === reservation.customerId)!;
}

export function toReservationListItem(
  db: MockDb,
  reservation: ReservationRecord,
): ReservationListItem {
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    car: toCarSummary(db, carOf(db, reservation)),
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    totalPrice: reservation.totalPrice,
    allowedActions: customerActions(reservation),
  };
}

export function toReservationDetails(
  db: MockDb,
  reservation: ReservationRecord,
): ReservationDetails {
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    createdAt: reservation.createdAt.toISOString(),
    car: toCarSummary(db, carOf(db, reservation)),
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    days: reservation.days,
    dailyRate: reservation.dailyRate,
    totalPrice: reservation.totalPrice,
    driver: reservation.driver,
    payment: reservation.payment
      ? { amount: reservation.payment.amount, paidAt: reservation.payment.paidAt.toISOString() }
      : null,
    history: reservation.history.map((entry) => toHistoryEntry(db, entry, false)),
    allowedActions: customerActions(reservation),
  };
}

export function toStaffReservationListItem(
  db: MockDb,
  reservation: ReservationRecord,
): StaffReservationListItem {
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    customer: toCustomerSummary(customerOf(db, reservation)),
    car: toStaffCarSummary(db, carOf(db, reservation)),
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    totalPrice: reservation.totalPrice,
  };
}

export function toStaffReservationDetails(
  db: MockDb,
  reservation: ReservationRecord,
  now: Date,
): StaffReservationDetails {
  const car = carOf(db, reservation);
  return {
    ...toReservationDetails(db, reservation),
    customer: toCustomerSummary(customerOf(db, reservation)),
    car: toStaffCarSummary(db, car),
    carMileage: car.mileage,
    notes: reservation.notes,
    handovers: reservation.handovers.map((handover) => ({
      kind: handover.kind,
      occurredAt: handover.occurredAt.toISOString(),
      mileage: handover.mileage,
      energyLevel: handover.energyLevel,
      note: handover.note,
      performedBy: fullName(db.users.find((user) => user.id === handover.performedBy)),
    })),
    history: reservation.history.map((entry) => toHistoryEntry(db, entry, true)),
    allowedActions: staffActions(reservation, now),
    version: reservation.version,
  };
}

export function toFleetCarItem(db: MockDb, car: CarRecord, now: Date): FleetCarItem {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    registrationNumber: car.registrationNumber,
    make: make.name,
    model: model.name,
    categoryId: category.id,
    categoryName: category.name,
    transmission: car.transmission,
    fuelType: car.fuelType,
    mileage: car.mileage,
    status: operationalStatus(car, db.reservations, now),
    photoUrl: car.photoUrl,
  };
}

export function toFleetCarDetails(db: MockDb, car: CarRecord, now: Date): FleetCarDetails {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    registrationNumber: car.registrationNumber,
    makeId: make.id,
    make: make.name,
    modelId: model.id,
    model: model.name,
    categoryId: category.id,
    categoryName: category.name,
    transmission: car.transmission,
    drivetrain: car.drivetrain,
    fuelType: car.fuelType,
    seats: car.seats,
    mileage: car.mileage,
    equipmentIds: [...car.equipmentIds],
    carStatus: car.status,
    unavailableReason: car.unavailableReason,
    status: operationalStatus(car, db.reservations, now),
    photoUrl: car.photoUrl,
    statusHistory: db.carStatusHistory
      .filter((entry) => entry.carId === car.id)
      .map((entry) => ({
        fromStatus: entry.fromStatus,
        toStatus: entry.toStatus,
        reason: entry.reason,
        changedBy: fullName(db.users.find((user) => user.id === entry.changedBy)),
        changedAt: entry.changedAt.toISOString(),
      })),
    version: car.version,
  };
}
