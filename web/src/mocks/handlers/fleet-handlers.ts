import type {
  CarRequest,
  ChangeCarStatusRequest,
  FleetSummary,
  UpdateCarRequest,
} from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toFleetCarDetails, toFleetCarItem, toStaffReservationListItem } from '../db/mappers';
import { MOCK_STAFF_ID, mockDb } from '../db/mock-db';
import type { CarRecord } from '../db/records';
import {
  includesText,
  mock,
  paginate,
  problem,
  sortBy,
  validationProblem,
} from '../http/mock-http';
import { requestUser } from '../http/session';
import { BLOCKING_STATUSES, operationalStatus } from '../rules/reservation-rules';

/** Tiles of the fleet list (CRS-111): rented includes late returns, in service is a part of unavailable. */
export function fleetSummary(now: Date): FleetSummary {
  const db = mockDb();
  const statuses = db.cars.map((car) => operationalStatus(car, db.reservations, now));
  return {
    total: db.cars.length,
    available: statuses.filter((status) => status === 'Available' || status === 'Reserved').length,
    rented: statuses.filter((status) => status === 'Rented' || status === 'LateReturn').length,
    unavailable: statuses.filter((status) => status === 'Unavailable').length,
    inService: db.cars.filter(
      (car) => car.status === 'Unavailable' && car.unavailableReason === 'serwis',
    ).length,
  };
}

function validateCar(body: Partial<CarRequest>, carId: number | null) {
  const db = mockDb();
  const errors: Record<string, string> = {};
  if (!body.registrationNumber?.trim()) {
    errors['registrationNumber'] = 'Validation.Required';
  }
  if (!db.models.some((model) => model.id === body.modelId)) {
    errors['modelId'] = 'Validation.Required';
  }
  if (!db.categories.some((category) => category.id === body.categoryId)) {
    errors['categoryId'] = 'Validation.Required';
  }
  if (!Number.isInteger(body.seats) || body.seats! < 1) {
    errors['seats'] = 'Validation.OutOfRange';
  }
  if (!Number.isInteger(body.mileage) || body.mileage! < 0) {
    errors['mileage'] = 'Validation.OutOfRange';
  }
  if (Object.keys(errors).length > 0) {
    return validationProblem(errors);
  }

  const registration = body.registrationNumber!.trim().toUpperCase();
  if (db.cars.some((car) => car.id !== carId && car.registrationNumber === registration)) {
    return problem(409, 'Fleet.DuplicateRegistration');
  }
  return null;
}

function applyCar(car: CarRecord, body: CarRequest): void {
  car.registrationNumber = body.registrationNumber.trim().toUpperCase();
  car.modelId = body.modelId;
  car.categoryId = body.categoryId;
  car.transmission = body.transmission;
  car.drivetrain = body.drivetrain;
  car.fuelType = body.fuelType;
  car.seats = body.seats;
  car.mileage = body.mileage;
  car.equipmentIds = [...body.equipmentIds];
}

function findCar(id: unknown): CarRecord | undefined {
  return mockDb().cars.find((car) => car.id === Number(id));
}

/** Fleet (CRS-103, CRS-110, CRS-111). */
export const fleetHandlers = [
  mock('get', '/api/staff/cars/summary', () => HttpResponse.json(fleetSummary(new Date()))),

  mock('get', '/api/staff/cars', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const now = new Date();
    const statuses = url.searchParams.getAll('status');
    const category = Number(url.searchParams.get('category')) || null;
    const search = url.searchParams.get('search');

    const items = db.cars
      .map((car) => toFleetCarItem(db, car, now))
      .filter((car) => statuses.length === 0 || statuses.includes(car.status))
      .filter((car) => !category || car.categoryId === category)
      .filter((car) => includesText([car.registrationNumber, car.make, car.model], search));

    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      {
        registrationNumber: (car) => car.registrationNumber,
        make: (car) => `${car.make} ${car.model}`,
        mileage: (car) => car.mileage,
      },
      'registrationNumber',
    );
    return HttpResponse.json(paginate(sorted, url));
  }),

  mock('post', '/api/staff/cars', async ({ request }) => {
    const body = (await request.json()) as CarRequest;
    const invalid = validateCar(body, null);
    if (invalid) {
      return invalid;
    }
    const db = mockDb();
    const car: CarRecord = {
      id: db.nextId(),
      registrationNumber: '',
      modelId: 0,
      categoryId: 0,
      transmission: 'Manual',
      drivetrain: 'Fwd',
      fuelType: 'Petrol',
      seats: 5,
      mileage: 0,
      status: 'Available',
      unavailableReason: null,
      photoUrl: null,
      equipmentIds: [],
      version: 1,
    };
    applyCar(car, body);
    db.cars.push(car);
    return HttpResponse.json(toFleetCarDetails(db, car, new Date()), { status: 201 });
  }),

  mock('get', '/api/staff/cars/:id', ({ params }) => {
    const car = findCar(params['id']);
    return car
      ? HttpResponse.json(toFleetCarDetails(mockDb(), car, new Date()))
      : problem(404, 'Fleet.CarNotFound');
  }),

  mock('put', '/api/staff/cars/:id', async ({ request, params }) => {
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const body = (await request.json()) as UpdateCarRequest;
    if (body.version !== car.version) {
      return problem(409, 'Fleet.ConcurrentModification');
    }
    const invalid = validateCar(body, car.id);
    if (invalid) {
      return invalid;
    }
    applyCar(car, body);
    car.version++;
    return HttpResponse.json(toFleetCarDetails(mockDb(), car, new Date()));
  }),

  mock('post', '/api/staff/cars/:id/status', async ({ request, params }) => {
    const db = mockDb();
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const body = (await request.json()) as ChangeCarStatusRequest;
    if (body.version !== car.version) {
      return problem(409, 'Fleet.ConcurrentModification');
    }
    const now = new Date();
    db.carStatusHistory.push({
      carId: car.id,
      fromStatus: car.status,
      toStatus: body.status,
      reason: body.reason ?? null,
      changedBy: requestUser()?.id ?? MOCK_STAFF_ID,
      changedAt: now,
    });
    car.status = body.status;
    car.unavailableReason = body.status === 'Unavailable' ? (body.reason ?? null) : null;
    car.version++;
    return HttpResponse.json(toFleetCarDetails(db, car, now));
  }),

  mock('get', '/api/staff/cars/:id/upcoming-reservations', ({ params }) => {
    const db = mockDb();
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const now = new Date();
    return HttpResponse.json(
      db.reservations
        .filter((r) => r.carId === car.id && BLOCKING_STATUSES.includes(r.status) && r.endAt > now)
        .sort((a, b) => a.startAt.getTime() - b.startAt.getTime())
        .map((r) => toStaffReservationListItem(db, r)),
    );
  }),

  mock('post', '/api/staff/cars/:id/photo', async ({ request, params }) => {
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const file = (await request.formData()).get('file');
    const allowed = ['image/jpeg', 'image/png', 'image/webp'];
    if (!(file instanceof File) || !allowed.includes(file.type) || file.size > 5 * 1024 * 1024) {
      return validationProblem({ file: 'Fleet.InvalidPhoto' });
    }
    // The mock keeps the photo in memory for the session; the backend serves files under /media.
    car.photoUrl = URL.createObjectURL(file);
    car.version++;
    return HttpResponse.json(toFleetCarDetails(mockDb(), car, new Date()));
  }),
];
