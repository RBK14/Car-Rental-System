import type {
  CategoryItem,
  CategoryOption,
  CategoryRequest,
  UpdateCategoryRateRequest,
  UpdateCategoryRequest,
} from '@api/draft/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import type { CategoryRecord } from '../db/records';
import {
  includesText,
  mock,
  paginate,
  parseDate,
  problem,
  sortBy,
  validationProblem,
} from '../http/mock-http';
import { quote } from '../rules/pricing';

function toCategoryItem(category: CategoryRecord): CategoryItem {
  return {
    ...category,
    carCount: mockDb().cars.filter((car) => car.categoryId === category.id).length,
  };
}

function validateDailyRate(dailyRate: unknown) {
  return typeof dailyRate !== 'number' || dailyRate <= 0
    ? validationProblem({ dailyRate: 'Validation.OutOfRange' })
    : null;
}

function validateCategory(body: Partial<UpdateCategoryRequest>, categoryId: number | null) {
  const errors: Record<string, string> = {};
  if (!body.name?.trim()) {
    errors['name'] = 'Validation.Required';
  }
  if (body.deposit != null && body.deposit < 0) {
    errors['deposit'] = 'Validation.OutOfRange';
  }
  if (Object.keys(errors).length > 0) {
    return validationProblem(errors);
  }
  const name = body.name!.trim().toLocaleLowerCase('pl');
  const taken = mockDb().categories.some(
    (category) => category.id !== categoryId && category.name.toLocaleLowerCase('pl') === name,
  );
  return taken ? problem(409, 'Catalog.CategoryNameTaken') : null;
}

function findCategory(id: unknown): CategoryRecord | undefined {
  return mockDb().categories.find((item) => item.id === Number(id));
}

/**
 * Categories and daily rates (CRS-97, CRS-108, CRS-109): administrators manage them under /api/admin, staff reads
 * them under /api/staff, and anyone can preview a price. A new rate applies to new reservations only (RB-07).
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

  mock('get', '/api/catalog/price', ({ request }) => {
    const url = new URL(request.url);
    const category = findCategory(url.searchParams.get('categoryId'));
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const from = parseDate(url.searchParams.get('from'));
    const to = parseDate(url.searchParams.get('to'));
    if (!from || !to || to <= from) {
      return validationProblem({ to: 'Catalog.InvalidDateRange' });
    }
    return HttpResponse.json(quote(category.dailyRate, from, to));
  }),

  mock('get', '/api/admin/categories', ({ request }) => {
    const url = new URL(request.url);
    const isActive = url.searchParams.get('isActive');
    const items = mockDb()
      .categories.filter((category) =>
        includesText([category.name], url.searchParams.get('search')),
      )
      .filter((category) => isActive === null || String(category.isActive) === isActive)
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
    const body = (await request.json()) as CategoryRequest;
    const invalid = validateCategory(body, null) ?? validateDailyRate(body.dailyRate);
    if (invalid) {
      return invalid;
    }
    const db = mockDb();
    const category: CategoryRecord = {
      id: db.nextId(),
      name: body.name.trim(),
      description: body.description ?? null,
      dailyRate: body.dailyRate,
      deposit: body.deposit ?? null,
      isActive: body.isActive,
      version: 1,
    };
    db.categories.push(category);
    return HttpResponse.json(toCategoryItem(category), { status: 201 });
  }),

  mock('put', '/api/admin/categories/:id', async ({ request, params }) => {
    const category = findCategory(params['id']);
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const body = (await request.json()) as UpdateCategoryRequest;
    if (body.version !== category.version) {
      return problem(409, 'Catalog.ConcurrentModification');
    }
    const invalid = validateCategory(body, category.id);
    if (invalid) {
      return invalid;
    }
    category.name = body.name.trim();
    category.description = body.description ?? null;
    category.deposit = body.deposit ?? null;
    category.isActive = body.isActive;
    category.version++;
    return HttpResponse.json(toCategoryItem(category));
  }),

  mock('put', '/api/admin/categories/:id/rate', async ({ request, params }) => {
    const category = findCategory(params['id']);
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const body = (await request.json()) as UpdateCategoryRateRequest;
    if (body.version !== category.version) {
      return problem(409, 'Catalog.ConcurrentModification');
    }
    const invalid = validateDailyRate(body.dailyRate);
    if (invalid) {
      return invalid;
    }
    category.dailyRate = body.dailyRate;
    category.version++;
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
      return problem(409, 'Catalog.CategoryInUse');
    }
    db.categories.splice(index, 1);
    return new HttpResponse(null, { status: 204 });
  }),
];
