import type {
  CategoryItem,
  CategoryOption,
  CreateCategoryRequest,
  NameRequest,
  UpdateCategoryRateRequest,
} from '@api/draft/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import type { CategoryRecord } from '../db/records';
import {
  includesText,
  mock,
  paginate,
  problem,
  sortBy,
  validationProblem,
} from '../http/mock-http';

function toCategoryItem(category: CategoryRecord): CategoryItem {
  return {
    ...category,
    carCount: mockDb().cars.filter((car) => car.categoryId === category.id).length,
  };
}

function validateName(name: string | undefined, categoryId: number | null) {
  if (!name?.trim()) {
    return validationProblem({ name: 'Validation.Required' });
  }
  const normalized = name.trim().toLocaleLowerCase('pl');
  const taken = mockDb().categories.some(
    (category) =>
      category.id !== categoryId && category.name.toLocaleLowerCase('pl') === normalized,
  );
  return taken ? problem(409, 'Catalog.DuplicateCategoryName') : null;
}

function validateDailyRate(dailyRate: unknown) {
  return typeof dailyRate !== 'number' || dailyRate <= 0
    ? validationProblem({ dailyRate: 'Catalog.InvalidDailyRate' })
    : null;
}

function findCategory(id: unknown): CategoryRecord | undefined {
  return mockDb().categories.find((item) => item.id === Number(id));
}

/**
 * Categories and daily rates (CRS-97, CRS-109): administrators manage them under /api/admin, staff reads them under
 * /api/staff. A new rate applies to new reservations only (RB-07).
 */
export const categoriesHandlers = [
  mock('get', '/api/staff/categories', () => {
    const options: CategoryOption[] = mockDb().categories.map(({ id, name, dailyRate }) => ({
      id,
      name,
      dailyRate,
    }));
    return HttpResponse.json(options);
  }),

  mock('get', '/api/admin/categories', ({ request }) => {
    const url = new URL(request.url);
    const items = mockDb()
      .categories.filter((category) =>
        includesText([category.name], url.searchParams.get('search')),
      )
      .map(toCategoryItem);
    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      { name: (category) => category.name, dailyRate: (category) => category.dailyRate },
      'dailyRate',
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
      dailyRate: body.dailyRate,
    };
    db.categories.push(category);
    return HttpResponse.json(toCategoryItem(category), { status: 201 });
  }),

  mock('put', '/api/admin/categories/:id', async ({ request, params }) => {
    const category = findCategory(params['id']);
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const body = (await request.json()) as NameRequest;
    const invalid = validateName(body.name, category.id);
    if (invalid) {
      return invalid;
    }
    category.name = body.name.trim();
    return HttpResponse.json(toCategoryItem(category));
  }),

  mock('put', '/api/admin/categories/:id/rate', async ({ request, params }) => {
    const category = findCategory(params['id']);
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const body = (await request.json()) as UpdateCategoryRateRequest;
    const invalid = validateDailyRate(body.dailyRate);
    if (invalid) {
      return invalid;
    }
    category.dailyRate = body.dailyRate;
    return HttpResponse.json(toCategoryItem(category));
  }),

  mock('delete', '/api/admin/categories/:id', ({ params }) => {
    const db = mockDb();
    const id = Number(params['id']);
    const index = db.categories.findIndex((item) => item.id === id);
    if (index < 0) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    if (db.cars.some((car) => car.categoryId === id)) {
      return problem(409, 'Catalog.CategoryHasCars');
    }
    db.categories.splice(index, 1);
    return new HttpResponse(null, { status: 204 });
  }),
];
