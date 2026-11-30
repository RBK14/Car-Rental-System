import type {
  CarResponse,
  CarUpcomingReservationItem,
  CatalogCarResponse,
  CategoryResponse,
  FeaturedCarResponse,
  FleetCarStatus,
  ReplacementCarItem,
  ReservationConflictItem,
  ReservationDetailsResponse,
  ReservationResponse,
  StaffReservationCarSummary,
  StaffReservationCustomer,
  StaffReservationDetails,
  StaffReservationListItem,
} from '@api/generated/model';
import { quote } from '../rules/pricing';
import { balanceOf, priceOf, rentalStatus } from '../rules/reservation-rules';
import type { MockDb } from './mock-db';
import type { CarRecord, CategoryRecord, ReservationRecord, UserRecord } from './records';

/** Converts database rows into the API responses of the backend's contract. */

function carNames(db: MockDb, car: CarRecord) {
  const model = db.models.find((item) => item.id === car.modelId)!;
  const make = db.makes.find((item) => item.id === model.makeId)!;
  const category = db.categories.find((item) => item.id === car.categoryId)!;
  return { model, make, category };
}

function carOf(db: MockDb, reservation: ReservationRecord): CarRecord {
  return db.cars.find((car) => car.id === reservation.carId)!;
}

function customerOf(db: MockDb, reservation: ReservationRecord): UserRecord {
  return db.users.find((user) => user.id === reservation.customerId)!;
}

function iso(date: Date | null): string | null {
  return date?.toISOString() ?? null;
}

/** A car of the public catalogue without the price of a period (featured cars, CRS-108). */
export function toFeaturedCarResponse(db: MockDb, car: CarRecord): FeaturedCarResponse {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    makeId: make.id,
    make: make.name,
    modelId: model.id,
    model: model.name,
    categoryId: category.id,
    category: category.name,
    transmission: car.transmission,
    drivetrain: car.drivetrain,
    fuelType: car.fuelType,
    seats: car.seats,
    photoUrl: car.photoUrl,
    equipment: car.equipmentIds.map((id) => ({
      id,
      name: db.equipment.find((item) => item.id === id)!.name,
    })),
    dailyRate: category.dailyRate,
  };
}

/** A car of the search results with the price of the period (CRS-104). */
export function toCatalogCarResponse(
  db: MockDb,
  car: CarRecord,
  period: { from: Date; to: Date },
): CatalogCarResponse {
  const price = quote(carNames(db, car).category.dailyRate, period.from, period.to);
  return { ...toFeaturedCarResponse(db, car), days: price.days, totalPrice: price.totalPrice };
}

export function toCustomer(user: UserRecord): StaffReservationCustomer {
  return {
    id: user.id,
    firstName: user.firstName,
    lastName: user.lastName,
    email: user.email,
    phoneNumber: user.phoneNumber,
  };
}

function toCarSummary(db: MockDb, car: CarRecord): StaffReservationCarSummary {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    registrationNumber: car.registrationNumber,
    make: make.name,
    model: model.name,
    categoryId: category.id,
    category: category.name,
    transmission: car.transmission,
  };
}

/** Fields every reservation response shares. */
function reservationFields(reservation: ReservationRecord) {
  const price = priceOf(reservation);
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    dailyRate: reservation.dailyRate,
    days: price.days,
    totalPrice: price.totalPrice,
    penaltyAmount: reservation.penaltyAmount,
    balance: balanceOf(reservation),
    createdAt: reservation.createdAt.toISOString(),
  };
}

export function toReservationResponse(
  db: MockDb,
  reservation: ReservationRecord,
): ReservationResponse {
  const car = carOf(db, reservation);
  return {
    ...reservationFields(reservation),
    carId: car.id,
    categoryId: car.categoryId,
    transmission: car.transmission,
  };
}

/** The customer's view of a reservation (CRS-112): the assigned car and the history without staff notes. */
export function toReservationDetailsResponse(
  db: MockDb,
  reservation: ReservationRecord,
): ReservationDetailsResponse {
  const car = carOf(db, reservation);
  const { make, model, category } = carNames(db, car);
  return {
    ...toReservationResponse(db, reservation),
    car: {
      id: car.id,
      make: make.name,
      model: model.name,
      categoryId: car.categoryId,
      category: category.name,
      transmission: car.transmission,
      photoUrl: car.photoUrl,
    },
    history: reservation.history.map((entry) => ({
      event: entry.event,
      fromStatus: entry.fromStatus,
      toStatus: entry.toStatus,
      changedAt: entry.changedAt.toISOString(),
      oldEndAt: iso(entry.oldEndAt),
      newEndAt: iso(entry.newEndAt),
      penaltyAmount: entry.penaltyAmount,
      penaltyReason: entry.penaltyReason,
    })),
  };
}

export function toStaffReservationListItem(
  db: MockDb,
  reservation: ReservationRecord,
): StaffReservationListItem {
  return {
    ...reservationFields(reservation),
    customer: toCustomer(customerOf(db, reservation)),
    car: toCarSummary(db, carOf(db, reservation)),
  };
}

export function toStaffReservationDetails(
  db: MockDb,
  reservation: ReservationRecord,
): StaffReservationDetails {
  const car = carOf(db, reservation);
  return {
    ...reservationFields(reservation),
    penaltyReason: reservation.penaltyReason,
    notes: reservation.notes,
    customer: toCustomer(customerOf(db, reservation)),
    car: { ...toCarSummary(db, car), mileage: car.mileage },
    payments: reservation.payments.map((payment) => ({
      id: payment.id,
      amount: payment.amount,
      paidAt: payment.paidAt.toISOString(),
    })),
    handoverProtocols: reservation.handovers.map((handover) => ({
      id: handover.id,
      kind: handover.kind,
      occurredAt: handover.occurredAt.toISOString(),
      mileage: handover.mileage,
      energyLevel: handover.energyLevel,
      note: handover.note,
      performedBy: handover.performedBy,
    })),
    history: reservation.history.map((entry) => ({
      id: entry.id,
      event: entry.event,
      fromStatus: entry.fromStatus,
      toStatus: entry.toStatus,
      oldCarId: entry.oldCarId,
      newCarId: entry.newCarId,
      oldEndAt: iso(entry.oldEndAt),
      newEndAt: iso(entry.newEndAt),
      penaltyAmount: entry.penaltyAmount,
      penaltyReason: entry.penaltyReason,
      changedBy: entry.changedBy,
      changedAt: entry.changedAt.toISOString(),
      note: entry.note,
    })),
  };
}

export function toConflictItem(
  db: MockDb,
  reservation: ReservationRecord,
  blocking: ReservationRecord | undefined,
): ReservationConflictItem {
  const car = carOf(db, reservation);
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    customer: toCustomer(customerOf(db, reservation)),
    car: toCarSummary(db, car),
    kind: blocking ? 'BlockingRental' : car.status === 'Retired' ? 'CarRetired' : 'CarUnavailable',
    blockingRental: blocking
      ? {
          id: blocking.id,
          number: blocking.number,
          status: blocking.status,
          endAt: blocking.endAt.toISOString(),
        }
      : null,
    unavailableReason: blocking ? null : car.unavailableReason,
  };
}

/**
 * The stored status combined with the derived one, as the backend does (FleetCarStatuses.Resolve, CRS-111): retired
 * stays retired, a car at a customer shows that, a reservation shows only on an available car.
 */
function currentStatus(db: MockDb, car: CarRecord, now: Date): FleetCarStatus {
  if (car.status === 'Retired') {
    return 'Retired';
  }
  const derived = rentalStatus(car, db.reservations, now);
  if (derived === 'LateReturn' || derived === 'Rented') {
    return derived;
  }
  if (car.status === 'Unavailable') {
    return 'Unavailable';
  }
  return derived === 'Reserved' ? 'Reserved' : 'Available';
}

export function toCarResponse(db: MockDb, car: CarRecord): CarResponse {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    registrationNumber: car.registrationNumber,
    makeId: make.id,
    make: make.name,
    modelId: model.id,
    model: model.name,
    categoryId: category.id,
    category: category.name,
    transmission: car.transmission,
    drivetrain: car.drivetrain,
    fuelType: car.fuelType,
    seats: car.seats,
    mileage: car.mileage,
    status: car.status,
    currentStatus: currentStatus(db, car, new Date()),
    unavailableReason: car.unavailableReason,
    photoUrl: car.photoUrl,
    equipment: car.equipmentIds.map((id) => ({
      id,
      name: db.equipment.find((item) => item.id === id)!.name,
    })),
  };
}

export function toReplacementCarItem(db: MockDb, car: CarRecord): ReplacementCarItem {
  const { make, model, category } = carNames(db, car);
  return {
    id: car.id,
    registrationNumber: car.registrationNumber,
    make: make.name,
    model: model.name,
    categoryId: category.id,
    category: category.name,
    transmission: car.transmission,
    fuelType: car.fuelType,
    seats: car.seats,
    mileage: car.mileage,
    photoUrl: car.photoUrl,
  };
}

export function toUpcomingReservationItem(
  db: MockDb,
  reservation: ReservationRecord,
): CarUpcomingReservationItem {
  return {
    id: reservation.id,
    number: reservation.number,
    status: reservation.status,
    startAt: reservation.startAt.toISOString(),
    endAt: reservation.endAt.toISOString(),
    customer: toCustomer(customerOf(db, reservation)),
  };
}

export function toCategoryResponse(db: MockDb, category: CategoryRecord): CategoryResponse {
  return {
    ...category,
    carCount: db.cars.filter((car) => car.categoryId === category.id).length,
  };
}
