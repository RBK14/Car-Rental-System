import type { CatalogCarDetails, CatalogFiltersResponse } from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toCatalogCarItem } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import { mock, paginate, parseDate, problem, sortBy, validationProblem } from '../http/mock-http';
import { quote } from '../rules/pricing';
import { isCarFree } from '../rules/reservation-rules';

/** The rental period [from, to), or null when missing or not ordered (RB-02). */
export function periodOf(url: URL): { from: Date; to: Date } | null {
  const from = parseDate(url.searchParams.get('from'));
  const to = parseDate(url.searchParams.get('to'));
  return from && to && from < to ? { from, to } : null;
}

const invalidDateRange = () => validationProblem({ to: 'Catalog.InvalidDateRange' });

/** Public catalog (CRS-104, CRS-108): filters, featured cars, search, car details and price preview. */
export const catalogHandlers = [
  mock('get', '/api/catalog/filters', () => {
    const db = mockDb();
    const rates = db.categories.map((category) => category.dailyRate);
    const body: CatalogFiltersResponse = {
      categories: db.categories.map(({ id, name, dailyRate }) => ({ id, name, dailyRate })),
      makes: [...db.makes].sort((a, b) => a.name.localeCompare(b.name, 'pl')),
      transmissions: ['Manual', 'Automatic'],
      drivetrains: ['Fwd', 'Rwd', 'Awd'],
      fuelTypes: ['Petrol', 'Diesel', 'Hybrid', 'Electric'],
      minDailyRate: Math.min(...rates),
      maxDailyRate: Math.max(...rates),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/catalog/featured', () => {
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
    if (!period) {
      return invalidDateRange();
    }

    const now = new Date();
    const categories = url.searchParams.getAll('category').map(Number);
    const makes = url.searchParams.getAll('make').map(Number);
    const transmission = url.searchParams.get('transmission');
    const drivetrain = url.searchParams.get('drivetrain');
    const fuelType = url.searchParams.get('fuelType');
    const seats = Number(url.searchParams.get('seats') ?? 0);
    const priceMax = Number(url.searchParams.get('priceMax') ?? Infinity);

    const items = db.cars
      .filter((car) => isCarFree(car, db.reservations, period.from, period.to, now))
      .filter((car) => {
        const makeId = db.models.find((model) => model.id === car.modelId)!.makeId;
        return makes.length === 0 || makes.includes(makeId);
      })
      .map((car) => toCatalogCarItem(db, car, period))
      .filter((car) => categories.length === 0 || categories.includes(car.categoryId))
      .filter((car) => !transmission || car.transmission === transmission)
      .filter((car) => !drivetrain || car.drivetrain === drivetrain)
      .filter((car) => !fuelType || car.fuelType === fuelType)
      .filter((car) => car.seats >= seats && car.dailyRate <= priceMax);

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
    const car = db.cars.find((item) => item.id === Number(params['id']));
    if (!car || car.status === 'Retired') {
      return problem(404, 'Fleet.CarNotFound');
    }
    const period = periodOf(new URL(request.url));
    if (!period) {
      return invalidDateRange();
    }

    const body: CatalogCarDetails = {
      ...toCatalogCarItem(db, car, period),
      equipment: car.equipmentIds.map((id) => db.equipment.find((item) => item.id === id)!.name),
      available: isCarFree(car, db.reservations, period.from, period.to, new Date()),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/catalog/price', ({ request }) => {
    const url = new URL(request.url);
    const category = mockDb().categories.find(
      (item) => item.id === Number(url.searchParams.get('categoryId')),
    );
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const period = periodOf(url);
    return period
      ? HttpResponse.json(quote(category.dailyRate, period.from, period.to))
      : invalidDateRange();
  }),
];
