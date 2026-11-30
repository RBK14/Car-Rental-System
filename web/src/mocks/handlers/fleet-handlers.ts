import type { FleetSummaryResponse } from '@api/generated/model';
import type { ChangeCarStatusRequest, SaveCarRequest } from '@api/generated/model';
import { HttpResponse } from 'msw';
import { toCarResponse, toUpcomingReservationItem } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import type { CarRecord } from '../db/records';
import {
  includesText,
  mock,
  paginate,
  problem,
  sortBy,
  validationProblem,
} from '../http/mock-http';
import { ACTIVE_STATUSES, rentalStatus } from '../rules/reservation-rules';

/**
 * Fleet tiles of the dashboard and the fleet list: non-retired cars, each counted once with the priority Late return →
 * Rented → Unavailable → Reserved → Available; `inService` is a part of unavailable (CRS-110, CRS-111).
 */
export function fleetSummary(now: Date): FleetSummaryResponse {
  const db = mockDb();
  const summary: FleetSummaryResponse = {
    total: 0,
    available: 0,
    reserved: 0,
    rented: 0,
    lateReturn: 0,
    unavailable: 0,
    inService: 0,
  };
  for (const car of db.cars.filter((item) => item.status !== 'Retired')) {
    summary.total++;
    const derived = rentalStatus(car, db.reservations, now);
    if (derived === 'LateReturn') {
      summary.lateReturn++;
    } else if (derived === 'Rented') {
      summary.rented++;
    } else if (car.status === 'Unavailable') {
      summary.unavailable++;
      if (car.unavailableReason === 'Service') {
        summary.inService++;
      }
    } else if (derived === 'Reserved') {
      summary.reserved++;
    } else {
      summary.available++;
    }
  }
  return summary;
}

function validateCar(body: Partial<SaveCarRequest>, carId: number | null) {
  const db = mockDb();
  const errors: Record<string, string> = {};
  if (!body.registrationNumber?.trim()) {
    errors['registrationNumber'] = 'Fleet.RegistrationNumberRequired';
  }
  if (!db.models.some((model) => model.id === body.modelId)) {
    errors['modelId'] = 'Fleet.UnknownModel';
  }
  if (!db.categories.some((category) => category.id === body.categoryId)) {
    errors['categoryId'] = 'Fleet.UnknownCategory';
  }
  if (!body.transmission) {
    errors['transmission'] = 'Fleet.InvalidTransmission';
  }
  if (!body.drivetrain) {
    errors['drivetrain'] = 'Fleet.InvalidDrivetrain';
  }
  if (!body.fuelType) {
    errors['fuelType'] = 'Fleet.InvalidFuelType';
  }
  if (!Number.isInteger(body.seats) || body.seats! < 1 || body.seats! > 9) {
    errors['seats'] = 'Fleet.SeatsOutOfRange';
  }
  if (!Number.isInteger(body.mileage) || body.mileage! < 0) {
    errors['mileage'] = 'Fleet.InvalidMileage';
  }
  if ((body.equipmentIds ?? []).some((id) => !db.equipment.some((item) => item.id === id))) {
    errors['equipmentIds'] = 'Fleet.UnknownEquipment';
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

function applyCar(car: CarRecord, body: SaveCarRequest): void {
  car.registrationNumber = body.registrationNumber.trim().toUpperCase();
  car.modelId = body.modelId;
  car.categoryId = body.categoryId;
  car.transmission = body.transmission!;
  car.drivetrain = body.drivetrain!;
  car.fuelType = body.fuelType!;
  car.seats = body.seats;
  car.mileage = body.mileage;
  car.equipmentIds = [...(body.equipmentIds ?? [])];
}

function findCar(id: unknown): CarRecord | undefined {
  return mockDb().cars.find((car) => car.id === Number(id));
}

/** Cars of the fleet, as in the backend (CRS-103). */
export const fleetHandlers = [
  mock('get', '/api/staff/cars', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const param = (name: string) => url.searchParams.get(name);
    const id = (name: string) => Number(param(name)) || null;

    const items = db.cars
      .map((car) => toCarResponse(db, car))
      .filter((car) => !param('status') || car.status === param('status'))
      .filter((car) => !id('categoryId') || car.categoryId === id('categoryId'))
      .filter((car) => !id('makeId') || car.makeId === id('makeId'))
      .filter((car) => !id('modelId') || car.modelId === id('modelId'))
      .filter((car) => !param('transmission') || car.transmission === param('transmission'))
      .filter((car) => !param('fuelType') || car.fuelType === param('fuelType'))
      .filter((car) =>
        includesText([car.registrationNumber, car.make, car.model], param('search')),
      );

    const sorted = sortBy(
      items,
      param('sort'),
      {
        registrationNumber: (car) => car.registrationNumber,
        make: (car) => car.make,
        model: (car) => car.model,
        category: (car) => car.category,
        seats: (car) => car.seats,
        mileage: (car) => car.mileage,
      },
      'registrationNumber',
    );
    return HttpResponse.json(paginate(sorted, url));
  }),

  mock('post', '/api/staff/cars', async ({ request }) => {
    const body = (await request.json()) as SaveCarRequest;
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
    };
    applyCar(car, body);
    db.cars.push(car);
    return HttpResponse.json(toCarResponse(db, car), { status: 201 });
  }),

  mock('get', '/api/staff/cars/:id', ({ params }) => {
    const car = findCar(params['id']);
    return car
      ? HttpResponse.json(toCarResponse(mockDb(), car))
      : problem(404, 'Fleet.CarNotFound');
  }),

  mock('put', '/api/staff/cars/:id', async ({ request, params }) => {
    const db = mockDb();
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const body = (await request.json()) as SaveCarRequest;
    const invalid = validateCar(body, car.id);
    if (invalid) {
      return invalid;
    }
    // RB-28: reservations guarantee the category and the transmission.
    const guaranteeChanged =
      body.categoryId !== car.categoryId || body.transmission !== car.transmission;
    const hasReservations = db.reservations.some(
      (r) => r.carId === car.id && ACTIVE_STATUSES.includes(r.status),
    );
    if (guaranteeChanged && hasReservations) {
      return problem(409, 'Fleet.CarHasReservations');
    }
    applyCar(car, body);
    return HttpResponse.json(toCarResponse(db, car));
  }),

  mock('put', '/api/staff/cars/:id/status', async ({ request, params }) => {
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const body = (await request.json()) as ChangeCarStatusRequest;
    if (!body.status || !['Available', 'Unavailable', 'Retired'].includes(body.status)) {
      return validationProblem({ status: 'Fleet.InvalidStatus' });
    }
    const reason = body.reason?.trim() || null;
    if (body.status === 'Unavailable' && !reason) {
      return validationProblem({ reason: 'Fleet.UnavailableReasonRequired' });
    }
    // Reservations of the car stay; they show up as conflicts (CRS-122).
    car.status = body.status;
    car.unavailableReason = body.status === 'Unavailable' ? reason : null;
    return HttpResponse.json(toCarResponse(mockDb(), car));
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
        .filter((r) => r.carId === car.id && ACTIVE_STATUSES.includes(r.status) && r.endAt > now)
        .sort((a, b) => a.startAt.getTime() - b.startAt.getTime())
        .map((r) => toUpcomingReservationItem(db, r)),
    );
  }),

  mock('post', '/api/staff/cars/:id/photo', async ({ request, params }) => {
    const car = findCar(params['id']);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const file = (await request.formData()).get('file');
    if (!(file instanceof File)) {
      return validationProblem({ file: 'Fleet.PhotoRequired' });
    }
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      return validationProblem({ file: 'Fleet.UnsupportedPhotoType' });
    }
    if (file.size > 5 * 1024 * 1024) {
      return validationProblem({ file: 'Fleet.PhotoTooLarge' });
    }
    // The mock keeps the photo in memory for the session; the backend serves files under /media.
    car.photoUrl = URL.createObjectURL(file);
    return HttpResponse.json(toCarResponse(mockDb(), car));
  }),
];

/** What CRS-111 adds to the fleet: the tiles of the fleet list. */
export const fleetExtrasHandlers = [
  mock('get', '/api/staff/cars/summary', () => HttpResponse.json(fleetSummary(new Date()))),
];
