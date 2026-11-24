import type {
  CategoryLookupResponse,
  ChangeDailyRateRequest,
  CreateCategoryRequest,
  RenameCategoryRequest,
} from '@api/generated/model';
import { HttpResponse } from 'msw';
import { toCategoryResponse } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import type { CategoryRecord } from '../db/records';
import { mock, paginate, problem, sortBy, validationProblem } from '../http/mock-http';

const MAX_DAILY_RATE = 10_000;

function validateName(name: string | undefined, categoryId: number | null) {
  if (!name?.trim()) {
    return validationProblem({ name: 'Catalog.NameRequired' });
  }
  const normalized = name.trim().toLocaleLowerCase('pl');
  const taken = mockDb().categories.some(
    (category) =>
      category.id !== categoryId && category.name.toLocaleLowerCase('pl') === normalized,
  );
  return taken ? problem(409, 'Catalog.CategoryNameTaken') : null;
}

/** RB-18: a positive rate with at most two decimal places. */
function validateDailyRate(dailyRate: unknown) {
  if (dailyRate === undefined || dailyRate === null) {
    return validationProblem({ dailyRate: 'Catalog.DailyRateRequired' });
  }
  const valid =
    typeof dailyRate === 'number' &&
    dailyRate > 0 &&
    dailyRate <= MAX_DAILY_RATE &&
    Math.round(dailyRate * 100) === dailyRate * 100;
  return valid ? null : validationProblem({ dailyRate: 'Catalog.InvalidDailyRate' });
}

function findCategory(id: unknown): CategoryRecord | undefined {
  return mockDb().categories.find((item) => item.id === Number(id));
}

/**
 * Categories and daily rates, as in the backend (CRS-97, CRS-109): administrators manage them under /api/admin, staff
 * reads the names under /api/staff. A new rate applies to new reservations only (RB-07).
 */
export const categoriesHandlers = [
  mock('get', '/api/staff/categories', () => {
    const lookup: CategoryLookupResponse[] = [...mockDb().categories]
      .sort((a, b) => a.name.localeCompare(b.name, 'pl'))
      .map(({ id, name }) => ({ id, name }));
    return HttpResponse.json(lookup);
  }),

  mock('get', '/api/admin/categories', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const items = db.categories.map((category) => toCategoryResponse(db, category));
    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      { name: (category) => category.name, dailyRate: (category) => category.dailyRate },
      'name',
    );
    return HttpResponse.json(paginate(sorted, url));
  }),

  mock('post', '/api/admin/categories', async ({ request }) => {
    const body = (await request.json()) as CreateCategoryRequest;
    const invalid = validateDailyRate(body.dailyRate) ?? validateName(body.name, null);
    if (invalid) {
      return invalid;
    }
    const db = mockDb();
    const category: CategoryRecord = {
      id: db.nextId(),
      name: body.name.trim(),
      dailyRate: body.dailyRate!,
    };
    db.categories.push(category);
    return HttpResponse.json(toCategoryResponse(db, category), { status: 201 });
  }),

  mock('get', '/api/admin/categories/:id', ({ params }) => {
    const category = findCategory(params['id']);
    return category
      ? HttpResponse.json(toCategoryResponse(mockDb(), category))
      : problem(404, 'Catalog.CategoryNotFound');
  }),

  mock('put', '/api/admin/categories/:id', async ({ request, params }) => {
    const category = findCategory(params['id']);
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const body = (await request.json()) as RenameCategoryRequest;
    const invalid = validateName(body.name, category.id);
    if (invalid) {
      return invalid;
    }
    category.name = body.name.trim();
    return HttpResponse.json(toCategoryResponse(mockDb(), category));
  }),

  mock('put', '/api/admin/categories/:id/rate', async ({ request, params }) => {
    const category = findCategory(params['id']);
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const body = (await request.json()) as ChangeDailyRateRequest;
    const invalid = validateDailyRate(body.dailyRate);
    if (invalid) {
      return invalid;
    }
    category.dailyRate = body.dailyRate!;
    return HttpResponse.json(toCategoryResponse(mockDb(), category));
  }),

  mock('delete', '/api/admin/categories/:id', ({ params }) => {
    const db = mockDb();
    const id = Number(params['id']);
    const index = db.categories.findIndex((item) => item.id === id);
    if (index < 0) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    if (db.cars.some((car) => car.categoryId === id)) {
      return problem(409, 'Catalog.CategoryInUse');
    }
    db.categories.splice(index, 1);
    return new HttpResponse(null, { status: 204 });
  }),
];
