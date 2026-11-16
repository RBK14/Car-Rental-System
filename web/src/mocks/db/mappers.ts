import type {
  CatalogCarItem,
  CustomerSummary,
  FleetCarDetails,
  FleetCarItem,
  ReservationCar,
  ReservationDetails,
  ReservationHistoryEntry,
  ReservationListItem,
  StaffReservationCar,
  StaffReservationDetails,
  StaffReservationListItem,
} from '@api/draft/model';
import { quote } from '../rules/pricing';
import {
  balanceOf,
  customerActions,
  operationalStatus,
  priceOf,
  staffActions,
} from '../rules/reservation-rules';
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

function carLabel(db: MockDb, carId: number | null): string | null {
  const car = db.cars.find((item) => item.id === carId);
  if (!car) {
    return null;
  }
  const { make, model } = carNames(db, car);
  return `${make.name} ${model.name} (${car.registrationNumber})`;
}

export function toCatalogCarItem(
  db: MockDb,
  car: CarRecord,
  period: { from: Date; to: Date } | null,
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
    quote: period ? quote(category.dailyRate, period.from, period.to) : null,
  };
}

function toReservationCar(db: MockDb, car: CarRecord): ReservationCar {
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

function toStaffReservationCar(db: MockDb, car: CarRecord): StaffReservationCar {
  return { ...toReservationCar(db, car), registrationNumber: car.registrationNumber };
}

export function toCustomerSummary(user: UserRecord): CustomerSummary {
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
    oldCar: carLabel(db, entry.oldCarId),
    newCar: carLabel(db, entry.newCarId),
    oldEndAt: entry.oldEndAt?.toISOString() ?? null,
    newEndAt: entry.newEndAt?.toISOString() ?? null,
    penaltyAmount: entry.penaltyAmount,
    penaltyReason: entry.penaltyReason,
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
    car: toReservationCar(db, carOf(db, reservation)),
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    totalPrice: priceOf(reservation).totalPrice,
    balance: balanceOf(reservation),
    allowedActions: customerActions(reservation),
  };
}

export function toReservationDetails(
  db: MockDb,
  reservation: ReservationRecord,
): ReservationDetails {
  const price = priceOf(reservation);
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    createdAt: reservation.createdAt.toISOString(),
    car: toReservationCar(db, carOf(db, reservation)),
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    days: price.days,
    dailyRate: reservation.dailyRate,
    totalPrice: price.totalPrice,
    penaltyAmount: reservation.penaltyAmount,
    penaltyReason: reservation.penaltyReason,
    balance: balanceOf(reservation),
    payments: reservation.payments.map((payment) => ({
      amount: payment.amount,
      paidAt: payment.paidAt.toISOString(),
    })),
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
    car: toStaffReservationCar(db, carOf(db, reservation)),
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    totalPrice: priceOf(reservation).totalPrice,
    balance: balanceOf(reservation),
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
    car: toStaffReservationCar(db, car),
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
    seats: car.seats,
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
