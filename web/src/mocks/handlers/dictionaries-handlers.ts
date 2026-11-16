import type { ModelRequest, NameRequest } from '@api/draft/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import { mock, problem, validationProblem } from '../http/mock-http';

interface NamedRecord {
  id: number;
  name: string;
}

function isNameTaken(
  items: readonly NamedRecord[],
  name: string,
  exceptId: number | null,
): boolean {
  const normalized = name.trim().toLocaleLowerCase('pl');
  return items.some(
    (item) => item.id !== exceptId && item.name.toLocaleLowerCase('pl') === normalized,
  );
}

/**
 * List, create and rename handlers of a name-only dictionary (makes, equipment). Staff reads it for the car form;
 * writes are for administrators (CRS-109).
 */
function namedDictionary(path: string, items: () => NamedRecord[]) {
  return [
    mock('get', path, () => HttpResponse.json(items())),

    mock('post', path, async ({ request }) => {
      const body = (await request.json()) as NameRequest;
      if (!body.name?.trim()) {
        return validationProblem({ name: 'Validation.Required' });
      }
      if (isNameTaken(items(), body.name, null)) {
        return problem(409, 'Fleet.DuplicateName');
      }
      const item = { id: mockDb().nextId(), name: body.name.trim() };
      items().push(item);
      return HttpResponse.json(item, { status: 201 });
    }),

    mock('put', `${path}/:id`, async ({ request, params }) => {
      const item = items().find((entry) => entry.id === Number(params['id']));
      if (!item) {
        return problem(404, 'Fleet.DictionaryItemNotFound');
      }
      const body = (await request.json()) as NameRequest;
      if (!body.name?.trim()) {
        return validationProblem({ name: 'Validation.Required' });
      }
      if (isNameTaken(items(), body.name, item.id)) {
        return problem(409, 'Fleet.DuplicateName');
      }
      item.name = body.name.trim();
      return HttpResponse.json(item);
    }),
  ];
}

function validateModel(body: Partial<ModelRequest>, exceptId: number | null) {
  const db = mockDb();
  if (!body.name?.trim()) {
    return validationProblem({ name: 'Validation.Required' });
  }
  if (!db.makes.some((make) => make.id === body.makeId)) {
    return validationProblem({ makeId: 'Validation.Required' });
  }
  const sameMake = db.models.filter((model) => model.makeId === body.makeId);
  return isNameTaken(sameMake, body.name, exceptId) ? problem(409, 'Fleet.DuplicateName') : null;
}

/** Fleet dictionaries under /api/admin: makes, models (filtered by make) and equipment. */
export const dictionariesHandlers = [
  ...namedDictionary('/api/admin/makes', () => mockDb().makes),
  ...namedDictionary('/api/admin/equipment', () => mockDb().equipment),

  mock('get', '/api/admin/models', ({ request }) => {
    const makeId = Number(new URL(request.url).searchParams.get('makeId')) || null;
    return HttpResponse.json(
      mockDb().models.filter((model) => makeId === null || model.makeId === makeId),
    );
  }),

  mock('post', '/api/admin/models', async ({ request }) => {
    const body = (await request.json()) as ModelRequest;
    const invalid = validateModel(body, null);
    if (invalid) {
      return invalid;
    }
    const model = { id: mockDb().nextId(), makeId: body.makeId, name: body.name.trim() };
    mockDb().models.push(model);
    return HttpResponse.json(model, { status: 201 });
  }),

  mock('put', '/api/admin/models/:id', async ({ request, params }) => {
    const model = mockDb().models.find((item) => item.id === Number(params['id']));
    if (!model) {
      return problem(404, 'Fleet.DictionaryItemNotFound');
    }
    const body = (await request.json()) as ModelRequest;
    const invalid = validateModel(body, model.id);
    if (invalid) {
      return invalid;
    }
    model.makeId = body.makeId;
    model.name = body.name.trim();
    return HttpResponse.json(model);
  }),
];
