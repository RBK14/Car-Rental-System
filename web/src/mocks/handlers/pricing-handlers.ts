import type {
  CategoryItem,
  CategoryRequest,
  PricingItem,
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

function validateCategory(body: Partial<CategoryRequest>, categoryId: number | null) {
  const errors: Record<string, string> = {};
  if (!body.name?.trim()) {
    errors['name'] = 'Validation.Required';
  }
  if (typeof body.dailyRate !== 'number' || body.dailyRate <= 0) {
    errors['dailyRate'] = 'Validation.OutOfRange';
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

function applyCategory(category: CategoryRecord, body: CategoryRequest): void {
  category.name = body.name.trim();
  category.description = body.description ?? null;
  category.dailyRate = body.dailyRate;
  category.deposit = body.deposit ?? null;
  category.isActive = body.isActive;
}

/** Pricing (staff) and categories (admin); a new rate applies to new reservations only (RB-07). */
export const pricingHandlers = [
  mock('get', '/api/staff/pricing', () => {
    const db = mockDb();
    const items: PricingItem[] = db.categories.map((category) => ({
      categoryId: category.id,
      categoryName: category.name,
      dailyRate: category.dailyRate,
      carCount: db.cars.filter((car) => car.categoryId === category.id).length,
    }));
    return HttpResponse.json(items);
  }),

  mock('get', '/api/staff/pricing/quote', ({ request }) => {
    const url = new URL(request.url);
    const category = mockDb().categories.find(
      (item) => item.id === Number(url.searchParams.get('categoryId')),
    );
    if (!category) {
      return problem(404, 'Catalog.CategoryNotFound');
    }
    const startAt = parseDate(url.searchParams.get('startAt'));
    const endAt = parseDate(url.searchParams.get('endAt'));
    if (!startAt || !endAt || endAt <= startAt) {
      return validationProblem({ endAt: 'Reservations.InvalidPeriod' });
    }
    return HttpResponse.json(quote(category.dailyRate, startAt, endAt));
  }),
];

export const categoriesHandlers = [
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
    const invalid = validateCategory(body, null);
    if (invalid) {
      return invalid;
    }
    const db = mockDb();
    const category: CategoryRecord = {
      id: db.nextId(),
      name: '',
      description: null,
      dailyRate: 0,
      deposit: null,
      isActive: true,
      version: 1,
    };
    applyCategory(category, body);
    db.categories.push(category);
    return HttpResponse.json(toCategoryItem(category), { status: 201 });
  }),

  mock('put', '/api/admin/categories/:id', async ({ request, params }) => {
    const category = mockDb().categories.find((item) => item.id === Number(params['id']));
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
    applyCategory(category, body);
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
