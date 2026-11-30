import type { CatalogCarDetailsResponse, CatalogFiltersResponse } from '@api/generated/model';
import { HttpResponse } from 'msw';
import { toCatalogCarResponse, toFeaturedCarResponse } from '../db/mappers';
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

/** Validation of the search filters, with the backend's codes. */
function invalidFilters(url: URL) {
  const positive = (name: string) => {
    const value = url.searchParams.get(name);
    return value === null || Number(value) > 0;
  };
  const oneOf = (name: string, values: readonly string[]) => {
    const value = url.searchParams.get(name);
    return value === null || values.includes(value);
  };
  if (!positive('priceMin')) {
    return validationProblem({ priceMin: 'Catalog.InvalidPriceMin' });
  }
  if (
    Number(url.searchParams.get('priceMin') ?? 0) >
    Number(url.searchParams.get('priceMax') ?? Infinity)
  ) {
    return validationProblem({ priceMin: 'Catalog.InvalidPriceRange' });
  }
  if (!positive('priceMax')) {
    return validationProblem({ priceMax: 'Catalog.InvalidPriceMax' });
  }
  if (!positive('seats')) {
    return validationProblem({ seats: 'Catalog.InvalidSeats' });
  }
  if (!oneOf('transmission', ['Manual', 'Automatic'])) {
    return validationProblem({ transmission: 'Catalog.InvalidTransmission' });
  }
  if (!oneOf('drivetrain', ['Fwd', 'Rwd', 'Awd'])) {
    return validationProblem({ drivetrain: 'Catalog.InvalidDrivetrain' });
  }
  if (!oneOf('fuelType', ['Petrol', 'Diesel', 'Hybrid', 'Electric'])) {
    return validationProblem({ fuelType: 'Catalog.InvalidFuelType' });
  }
  return null;
}

/** Car search and details, as in the backend (CRS-104). */
export const catalogHandlers = [
  mock('get', '/api/catalog/cars', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const period = periodOf(url);
    if (!period) {
      return invalidDateRange();
    }
    const invalid = invalidFilters(url);
    if (invalid) {
      return invalid;
    }

    const now = new Date();
    const param = (name: string) => url.searchParams.get(name);
    const number = (name: string) => (param(name) === null ? null : Number(param(name)));

    const items = db.cars
      .filter((car) => isCarFree(car, db.reservations, period.from, period.to, now))
      .map((car) => toCatalogCarResponse(db, car, period))
      .filter((car) => number('categoryId') === null || car.categoryId === number('categoryId'))
      .filter((car) => number('makeId') === null || car.makeId === number('makeId'))
      .filter((car) => !param('transmission') || car.transmission === param('transmission'))
      .filter((car) => !param('drivetrain') || car.drivetrain === param('drivetrain'))
      .filter((car) => !param('fuelType') || car.fuelType === param('fuelType'))
      .filter((car) => car.seats >= (number('seats') ?? 0))
      .filter((car) => car.dailyRate >= (number('priceMin') ?? 0))
      .filter((car) => car.dailyRate <= (number('priceMax') ?? Infinity));

    const sorted = sortBy(
      items,
      param('sort'),
      {
        price: (car) => car.dailyRate,
        make: (car) => car.make,
        model: (car) => car.model,
        seats: (car) => car.seats,
      },
      'price',
    );
    return HttpResponse.json(paginate(sorted, url));
  }),

  mock('get', '/api/catalog/cars/:id', ({ request, params }) => {
    const db = mockDb();
    const period = periodOf(new URL(request.url));
    if (!period) {
      return invalidDateRange();
    }
    const car = db.cars.find((item) => item.id === Number(params['id']));
    if (!car || car.status === 'Retired') {
      return problem(404, 'Catalog.CarNotFound');
    }

    const body: CatalogCarDetailsResponse = {
      car: toCatalogCarResponse(db, car, period),
      available: isCarFree(car, db.reservations, period.from, period.to, new Date()),
    };
    return HttpResponse.json(body);
  }),
];

/** What CRS-108 adds to the catalog: search filters, featured cars, the fleet and the price preview. */
export const catalogExtrasHandlers = [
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
        .map((car) => toFeaturedCarResponse(db, car)),
    );
  }),

  mock('get', '/api/catalog/fleet', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const items = db.cars
      .filter((car) => car.status !== 'Retired')
      .map((car) => toFeaturedCarResponse(db, car));
    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      {
        price: (car) => car.dailyRate,
        make: (car) => car.make,
        model: (car) => car.model,
        seats: (car) => car.seats,
      },
      'price',
    );
    return HttpResponse.json(paginate(sorted, url));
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
