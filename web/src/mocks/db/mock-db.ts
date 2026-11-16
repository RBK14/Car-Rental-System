import type { DriverDetails, ReservationStatus } from '@api/draft/model';
import { quote } from '../rules/pricing';
import type {
  CarRecord,
  CarStatusHistoryRecord,
  CategoryRecord,
  EquipmentRecord,
  MakeRecord,
  ModelRecord,
  ReservationRecord,
  UserRecord,
} from './records';

/**
 * In-memory database of the mocks, filled with the same fleet as the backend's development seed
 * (`DatabaseSeeder`) plus users and reservations in every status, dated relative to now so the dashboard always has
 * today's pick-ups and returns. State lives until the page reloads; tests call {@link resetMockDb}.
 */
export interface MockDb {
  users: UserRecord[];
  categories: CategoryRecord[];
  makes: MakeRecord[];
  models: ModelRecord[];
  equipment: EquipmentRecord[];
  cars: CarRecord[];
  carStatusHistory: CarStatusHistoryRecord[];
  reservations: ReservationRecord[];
  nextId: () => number;
}

export const MOCK_ADMIN_ID = 1;
export const MOCK_STAFF_ID = 2;
export const MOCK_CUSTOMER_ID = 1001;

const HOUR = 60 * 60 * 1000;
const DAY = 24 * HOUR;

const EQUIPMENT = [
  'Klimatyzacja',
  'Tempomat',
  'Apple CarPlay / Android Auto',
  'Nawigacja GPS',
  'Czujniki parkowania',
  'Kamera cofania',
  'Podgrzewane fotele',
  'Hak holowniczy',
];

/** Equipment per category as in the backend seed; higher categories include more. */
const EQUIPMENT_BY_CATEGORY: Readonly<Record<string, readonly string[]>> = {
  Ekonomiczna: ['Klimatyzacja'],
  Kompaktowa: ['Klimatyzacja', 'Tempomat', 'Apple CarPlay / Android Auto'],
  Średnia: [
    'Klimatyzacja',
    'Tempomat',
    'Apple CarPlay / Android Auto',
    'Nawigacja GPS',
    'Czujniki parkowania',
  ],
  SUV: [
    'Klimatyzacja',
    'Tempomat',
    'Apple CarPlay / Android Auto',
    'Nawigacja GPS',
    'Czujniki parkowania',
    'Kamera cofania',
    'Hak holowniczy',
  ],
  Premium: [
    'Klimatyzacja',
    'Tempomat',
    'Apple CarPlay / Android Auto',
    'Nawigacja GPS',
    'Czujniki parkowania',
    'Kamera cofania',
    'Podgrzewane fotele',
  ],
};

const CATEGORIES: readonly [string, number][] = [
  ['Ekonomiczna', 129],
  ['Kompaktowa', 159],
  ['Średnia', 199],
  ['SUV', 249],
  ['Premium', 349],
];

const MODELS: readonly [string, string][] = [
  ['Toyota', 'Yaris'],
  ['Toyota', 'Corolla'],
  ['Toyota', 'RAV4'],
  ['Skoda', 'Fabia'],
  ['Skoda', 'Octavia'],
  ['Volkswagen', 'Golf'],
  ['Volkswagen', 'Passat'],
  ['Volkswagen', 'Touran'],
  ['Kia', 'Ceed'],
  ['Kia', 'Sportage'],
  ['BMW', 'Seria 3'],
  ['BMW', 'X3'],
  ['Tesla', 'Model 3'],
];

type CarSeed = [
  string,
  string,
  string,
  CarRecord['transmission'],
  CarRecord['drivetrain'],
  CarRecord['fuelType'],
  number,
  number,
];

const CARS: readonly CarSeed[] = [
  ['WA 101AA', 'Yaris', 'Ekonomiczna', 'Manual', 'Fwd', 'Petrol', 5, 42_000],
  ['WA 102AA', 'Yaris', 'Ekonomiczna', 'Automatic', 'Fwd', 'Hybrid', 5, 18_000],
  ['WA 103AA', 'Fabia', 'Ekonomiczna', 'Manual', 'Fwd', 'Petrol', 5, 61_000],
  ['WA 104AA', 'Ceed', 'Kompaktowa', 'Manual', 'Fwd', 'Diesel', 5, 73_000],
  ['WA 105AA', 'Golf', 'Kompaktowa', 'Automatic', 'Fwd', 'Petrol', 5, 35_000],
  ['WA 106AA', 'Corolla', 'Kompaktowa', 'Automatic', 'Fwd', 'Hybrid', 5, 22_000],
  ['WA 107AA', 'Octavia', 'Średnia', 'Manual', 'Fwd', 'Diesel', 5, 88_000],
  ['WA 108AA', 'Octavia', 'Średnia', 'Automatic', 'Awd', 'Diesel', 5, 54_000],
  ['WA 109AA', 'Passat', 'Średnia', 'Automatic', 'Fwd', 'Petrol', 5, 47_000],
  ['WA 110AA', 'Touran', 'Średnia', 'Manual', 'Fwd', 'Diesel', 7, 92_000],
  ['WA 111AA', 'Sportage', 'SUV', 'Manual', 'Fwd', 'Petrol', 5, 39_000],
  ['WA 112AA', 'RAV4', 'SUV', 'Automatic', 'Awd', 'Hybrid', 5, 27_000],
  ['WA 113AA', 'Sportage', 'SUV', 'Automatic', 'Awd', 'Diesel', 5, 51_000],
  ['WA 114AA', 'Seria 3', 'Premium', 'Automatic', 'Rwd', 'Petrol', 5, 31_000],
  ['WA 115AA', 'X3', 'Premium', 'Automatic', 'Awd', 'Diesel', 5, 44_000],
  ['WA 116AA', 'Model 3', 'Premium', 'Automatic', 'Rwd', 'Electric', 5, 15_000],
];

function createUsers(): UserRecord[] {
  const user = (
    id: number,
    email: string,
    firstName: string,
    lastName: string,
    roles: UserRecord['roles'],
    phoneNumber: string | null = null,
  ): UserRecord => ({
    id,
    email,
    password: 'Haslo123!',
    firstName,
    lastName,
    phoneNumber,
    roles,
    isLocked: false,
  });

  return [
    user(MOCK_ADMIN_ID, 'admin@carrental.local', 'Adam', 'Administrator', ['Admin']),
    user(
      MOCK_STAFF_ID,
      'pracownik@carrental.local',
      'Ewa',
      'Pracownik',
      ['Staff'],
      '+48 600 100 200',
    ),
    user(
      MOCK_CUSTOMER_ID,
      'jan.kowalski@example.com',
      'Jan',
      'Kowalski',
      ['Customer'],
      '+48 501 222 333',
    ),
    user(1002, 'anna.nowak@example.com', 'Anna', 'Nowak', ['Customer'], '+48 502 444 555'),
    user(
      1003,
      'piotr.wisniewski@example.com',
      'Piotr',
      'Wiśniewski',
      ['Customer'],
      '+48 503 666 777',
    ),
  ];
}

function driverOf(user: UserRecord): DriverDetails {
  return {
    firstName: user.firstName,
    lastName: user.lastName,
    email: user.email,
    phoneNumber: user.phoneNumber ?? '',
    dateOfBirth: '1990-05-14',
    address: 'ul. Przykładowa 1, 00-001 Warszawa',
    drivingLicenceNumber: '01234/12/3456',
    drivingLicenceIssuedAt: '2010-06-01',
  };
}

export function createMockDb(now = new Date()): MockDb {
  let lastId = 5000;
  const nextId = () => ++lastId;

  const categories: CategoryRecord[] = CATEGORIES.map(([name, dailyRate], index) => ({
    id: index + 1,
    name,
    description: null,
    dailyRate,
    deposit: null,
    isActive: true,
    version: 1,
  }));

  const makes: MakeRecord[] = [...new Set(MODELS.map(([make]) => make))].map((name, index) => ({
    id: index + 1,
    name,
  }));

  const models: ModelRecord[] = MODELS.map(([make, name], index) => ({
    id: index + 1,
    makeId: makes.find((item) => item.name === make)!.id,
    name,
  }));

  const equipment: EquipmentRecord[] = EQUIPMENT.map((name, index) => ({ id: index + 1, name }));

  const cars: CarRecord[] = CARS.map(
    (
      [registrationNumber, model, category, transmission, drivetrain, fuelType, seats, mileage],
      index,
    ) => ({
      id: index + 1,
      registrationNumber,
      modelId: models.find((item) => item.name === model)!.id,
      categoryId: categories.find((item) => item.name === category)!.id,
      transmission,
      drivetrain,
      fuelType,
      seats,
      mileage,
      status: 'Available',
      unavailableReason: null,
      photoUrl: null,
      equipmentIds: EQUIPMENT_BY_CATEGORY[category]!.map(
        (name) => equipment.find((item) => item.name === name)!.id,
      ),
      version: 1,
    }),
  );

  // Not every car is available: one is in service (RB-11) and one is retired.
  const tesla = cars.find((car) => car.registrationNumber === 'WA 116AA')!;
  tesla.status = 'Unavailable';
  tesla.unavailableReason = 'serwis';
  const touran = cars.find((car) => car.registrationNumber === 'WA 110AA')!;
  touran.status = 'Retired';

  const carStatusHistory: CarStatusHistoryRecord[] = [
    {
      carId: tesla.id,
      fromStatus: 'Available',
      toStatus: 'Unavailable',
      reason: 'serwis',
      changedBy: MOCK_STAFF_ID,
      changedAt: new Date(now.getTime() - 2 * DAY),
    },
    {
      carId: touran.id,
      fromStatus: 'Available',
      toStatus: 'Retired',
      reason: null,
      changedBy: MOCK_ADMIN_ID,
      changedAt: new Date(now.getTime() - 30 * DAY),
    },
  ];

  const users = createUsers();
  const at = (offsetMs: number) => new Date(now.getTime() + offsetMs);
  let lastNumber = 24080;

  const reservation = (
    customerId: number,
    registrationNumber: string,
    startAt: Date,
    endAt: Date,
    status: ReservationStatus,
  ): ReservationRecord => {
    const car = cars.find((item) => item.registrationNumber === registrationNumber)!;
    const category = categories.find((item) => item.id === car.categoryId)!;
    const price = quote(category.dailyRate, startAt, endAt);
    const createdAt = new Date(Math.min(startAt.getTime(), now.getTime()) - 3 * DAY);
    const paid = status !== 'PendingPayment' && status !== 'Cancelled';

    const record: ReservationRecord = {
      id: nextId(),
      number: `AUT-${++lastNumber}`,
      customerId,
      carId: car.id,
      startAt,
      endAt,
      dailyRate: price.dailyRate,
      days: price.days,
      totalPrice: price.totalPrice,
      status,
      driver: driverOf(users.find((user) => user.id === customerId)!),
      notes: null,
      createdAt,
      payment: paid
        ? { amount: price.totalPrice, paidAt: createdAt, idempotencyKey: crypto.randomUUID() }
        : null,
      handovers: [],
      history: [
        {
          event: 'Created',
          fromStatus: null,
          toStatus: 'PendingPayment',
          changedAt: createdAt,
          changedBy: customerId,
          note: null,
        },
      ],
      version: 1,
    };

    if (paid) {
      record.history.push({
        event: 'Paid',
        fromStatus: 'PendingPayment',
        toStatus: 'Confirmed',
        changedAt: createdAt,
        changedBy: customerId,
        note: null,
      });
    }
    if (['CarIssued', 'LateReturn', 'Completed'].includes(status)) {
      record.handovers.push({
        kind: 'Issue',
        occurredAt: startAt,
        mileage: car.mileage - 400,
        energyLevel: 100,
        note: null,
        performedBy: MOCK_STAFF_ID,
      });
      record.history.push({
        event: 'Issued',
        fromStatus: 'Confirmed',
        toStatus: 'CarIssued',
        changedAt: startAt,
        changedBy: MOCK_STAFF_ID,
        note: null,
      });
    }
    if (status === 'LateReturn') {
      record.history.push({
        event: 'MarkedLate',
        fromStatus: 'CarIssued',
        toStatus: 'LateReturn',
        changedAt: at(-12 * HOUR),
        changedBy: MOCK_STAFF_ID,
        note: null,
      });
    }
    if (status === 'Completed') {
      record.handovers.push({
        kind: 'Return',
        occurredAt: endAt,
        mileage: car.mileage,
        energyLevel: 80,
        note: null,
        performedBy: MOCK_STAFF_ID,
      });
      record.history.push({
        event: 'Returned',
        fromStatus: 'CarIssued',
        toStatus: 'Completed',
        changedAt: endAt,
        changedBy: MOCK_STAFF_ID,
        note: null,
      });
    }
    if (status === 'Cancelled') {
      record.history.push({
        event: 'Cancelled',
        fromStatus: 'PendingPayment',
        toStatus: 'Cancelled',
        changedAt: at(-9 * DAY),
        changedBy: customerId,
        note: null,
      });
    }
    if (status === 'NoShow') {
      record.history.push({
        event: 'MarkedNoShow',
        fromStatus: 'Confirmed',
        toStatus: 'NoShow',
        changedAt: at(-14 * DAY),
        changedBy: MOCK_STAFF_ID,
        note: null,
      });
    }

    return record;
  };

  const reservations: ReservationRecord[] = [
    reservation(MOCK_CUSTOMER_ID, 'WA 105AA', at(3 * DAY), at(6 * DAY), 'PendingPayment'),
    reservation(MOCK_CUSTOMER_ID, 'WA 112AA', at(2 * HOUR), at(4 * DAY), 'Confirmed'),
    reservation(MOCK_CUSTOMER_ID, 'WA 102AA', at(-20 * DAY), at(-17 * DAY), 'Completed'),
    reservation(MOCK_CUSTOMER_ID, 'WA 104AA', at(-10 * DAY), at(-8 * DAY), 'Cancelled'),
    reservation(1002, 'WA 109AA', at(-3 * DAY), at(5 * HOUR), 'CarIssued'),
    reservation(1002, 'WA 114AA', at(-6 * DAY), at(-1 * DAY), 'LateReturn'),
    reservation(1003, 'WA 108AA', at(-1 * DAY), at(2 * DAY), 'Confirmed'),
    reservation(1003, 'WA 101AA', at(-15 * DAY), at(-13 * DAY), 'NoShow'),
  ];

  return {
    users,
    categories,
    makes,
    models,
    equipment,
    cars,
    carStatusHistory,
    reservations,
    nextId,
  };
}

let db = createMockDb();

/** The current in-memory database. */
export function mockDb(): MockDb {
  return db;
}

/** Restores the initial data; tests call it before each test. */
export function resetMockDb(now = new Date()): void {
  db = createMockDb(now);
}
