import type { CatalogCarDetails, CatalogFiltersResponse } from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toCatalogCarItem } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import { mock, paginate, parseDate, problem, sortBy, validationProblem } from '../http/mock-http';
import { isCarFree } from '../rules/reservation-rules';

/** Rental period from the query; `undefined` when not given, `null` when invalid (RB-02). */
function periodOf(url: URL): { startAt: Date; endAt: Date } | null | undefined {
  const start = url.searchParams.get('startAt');
  const end = url.searchParams.get('endAt');
  if (!start && !end) {
    return undefined;
  }
  const startAt = parseDate(start);
  const endAt = parseDate(end);
  return startAt && endAt && startAt < endAt ? { startAt, endAt } : null;
}

export const catalogHandlers = [
  mock('get', '/api/catalog/filters', () => {
    const db = mockDb();
    const rentable = db.cars.filter((car) => car.status === 'Available');
    const rates = db.categories.filter((category) => category.isActive).map((c) => c.dailyRate);
    const body: CatalogFiltersResponse = {
      categories: db.categories
        .filter((category) => category.isActive)
        .map(({ id, name, dailyRate }) => ({ id, name, dailyRate })),
      transmissions: ['Manual', 'Automatic'],
      fuelTypes: ['Petrol', 'Diesel', 'Hybrid', 'Electric'],
      drivetrains: ['Fwd', 'Rwd', 'Awd'],
      seats: [...new Set(rentable.map((car) => car.seats))].sort((a, b) => a - b),
      minDailyRate: Math.min(...rates),
      maxDailyRate: Math.max(...rates),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/catalog/cars/featured', () => {
    const db = mockDb();
    const featured = ['WA 106AA', 'WA 107AA', 'WA 112AA'];
    return HttpResponse.json(
      db.cars
        .filter((car) => featured.includes(car.registrationNumber))
        .map((car) => toCatalogCarItem(db, car, null)),
    );
  }),

  mock('get', '/api/catalog/cars', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const period = periodOf(url);
    if (period === null) {
      return validationProblem({ endAt: 'Reservations.InvalidPeriod' });
    }

    const now = new Date();
    const categoryIds = url.searchParams.getAll('categoryId').map(Number);
    const transmission = url.searchParams.get('transmission');
    const fuelType = url.searchParams.get('fuelType');
    const drivetrain = url.searchParams.get('drivetrain');
    const minSeats = Number(url.searchParams.get('minSeats') ?? 0);
    const maxDailyRate = Number(url.searchParams.get('maxDailyRate') ?? Infinity);

    const items = db.cars
      .filter((car) => car.status === 'Available')
      .filter(
        (car) => !period || isCarFree(car, db.reservations, period.startAt, period.endAt, now),
      )
      .map((car) => toCatalogCarItem(db, car, period ?? null))
      .filter((car) => categoryIds.length === 0 || categoryIds.includes(car.categoryId))
      .filter((car) => !transmission || car.transmission === transmission)
      .filter((car) => !fuelType || car.fuelType === fuelType)
      .filter((car) => !drivetrain || car.drivetrain === drivetrain)
      .filter((car) => car.seats >= minSeats && car.dailyRate <= maxDailyRate);

    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      { price: (car) => car.dailyRate, name: (car) => `${car.make} ${car.model}` },
      'price,name',
    );
    return HttpResponse.json(paginate(sorted, url));
  }),

  mock('get', '/api/catalog/cars/:id', ({ request, params }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const car = db.cars.find((item) => item.id === Number(params['id']));
    if (!car || car.status === 'Retired') {
      return problem(404, 'Fleet.CarNotFound');
    }
    const period = periodOf(url);
    if (period === null) {
      return validationProblem({ endAt: 'Reservations.InvalidPeriod' });
    }

    const body: CatalogCarDetails = {
      ...toCatalogCarItem(db, car, period ?? null),
      equipment: car.equipmentIds.map((id) => db.equipment.find((item) => item.id === id)!.name),
      available: period
        ? isCarFree(car, db.reservations, period.startAt, period.endAt, new Date())
        : null,
    };
    return HttpResponse.json(body);
  }),
];
