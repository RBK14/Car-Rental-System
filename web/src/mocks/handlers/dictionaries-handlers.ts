import type {
  CreateModelRequest,
  DictionaryNameRequest,
  EquipmentResponse,
  MakeResponse,
  ModelResponse,
} from '@api/generated/model';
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

function byName<T extends NamedRecord>(items: readonly T[]): T[] {
  return [...items].sort((a, b) => a.name.localeCompare(b.name, 'pl'));
}

const nameRequired = () => validationProblem({ name: 'Fleet.DictionaryNameRequired' });

function toMake(make: NamedRecord): MakeResponse {
  return { ...make, modelCount: mockDb().models.filter((m) => m.makeId === make.id).length };
}

function toModel(model: NamedRecord & { makeId: number }): ModelResponse {
  return { ...model, carCount: mockDb().cars.filter((car) => car.modelId === model.id).length };
}

function toEquipment(item: NamedRecord): EquipmentResponse {
  return {
    ...item,
    carCount: mockDb().cars.filter((car) => car.equipmentIds.includes(item.id)).length,
  };
}

/**
 * Create, rename and delete handlers of a dictionary under /api/admin/fleet. A name is unique (models: within the
 * make); an item in use cannot be deleted (CRS-109, CRS-119).
 */
function dictionaryWrites<T extends NamedRecord>(options: {
  path: string;
  items: () => T[];
  scope: (item: T) => readonly T[];
  create: (name: string, body: Record<string, unknown>) => T | Response;
  respond: (item: T) => MakeResponse | ModelResponse | EquipmentResponse;
  inUse: (item: T) => boolean;
  notFound: string;
  nameTaken: string;
}) {
  const find = (id: unknown) => options.items().find((item) => item.id === Number(id));
  return [
    mock('post', options.path, async ({ request }) => {
      const body = (await request.json()) as DictionaryNameRequest & Record<string, unknown>;
      if (!body.name?.trim()) {
        return nameRequired();
      }
      const item = options.create(body.name.trim(), body);
      if (item instanceof Response) {
        return item;
      }
      if (isNameTaken(options.scope(item), item.name, null)) {
        return problem(409, options.nameTaken);
      }
      options.items().push(item);
      return HttpResponse.json(options.respond(item), { status: 201 });
    }),

    mock('put', `${options.path}/:id`, async ({ request, params }) => {
      const item = find(params['id']);
      if (!item) {
        return problem(404, options.notFound);
      }
      const body = (await request.json()) as DictionaryNameRequest;
      if (!body.name?.trim()) {
        return nameRequired();
      }
      if (isNameTaken(options.scope(item), body.name, item.id)) {
        return problem(409, options.nameTaken);
      }
      item.name = body.name.trim();
      return HttpResponse.json(options.respond(item));
    }),

    mock('delete', `${options.path}/:id`, ({ params }) => {
      const item = find(params['id']);
      if (!item) {
        return problem(404, options.notFound);
      }
      if (options.inUse(item)) {
        return problem(409, 'Fleet.DictionaryItemInUse');
      }
      options.items().splice(options.items().indexOf(item), 1);
      return new HttpResponse(null, { status: 204 });
    }),
  ];
}

/** Fleet dictionaries, as in the backend: staff reads them for the car form, administrators manage them. */
export const dictionariesHandlers = [
  mock('get', '/api/staff/fleet/makes', () =>
    HttpResponse.json(byName(mockDb().makes).map(toMake)),
  ),

  mock('get', '/api/staff/fleet/models', ({ request }) => {
    const makeId = Number(new URL(request.url).searchParams.get('makeId')) || null;
    return HttpResponse.json(
      byName(mockDb().models.filter((model) => makeId === null || model.makeId === makeId)).map(
        toModel,
      ),
    );
  }),

  mock('get', '/api/staff/fleet/equipment', () =>
    HttpResponse.json(byName(mockDb().equipment).map(toEquipment)),
  ),

  ...dictionaryWrites({
    path: '/api/admin/fleet/makes',
    items: () => mockDb().makes,
    scope: () => mockDb().makes,
    create: (name) => ({ id: mockDb().nextId(), name }),
    respond: toMake,
    inUse: (make) => mockDb().models.some((model) => model.makeId === make.id),
    notFound: 'Fleet.MakeNotFound',
    nameTaken: 'Fleet.MakeNameTaken',
  }),

  ...dictionaryWrites({
    path: '/api/admin/fleet/models',
    items: () => mockDb().models,
    scope: (model) => mockDb().models.filter((item) => item.makeId === model.makeId),
    create: (name, body) => {
      const makeId = (body as Partial<CreateModelRequest>).makeId;
      if (!makeId) {
        return validationProblem({ makeId: 'Fleet.MakeRequired' });
      }
      if (!mockDb().makes.some((make) => make.id === makeId)) {
        return validationProblem({ makeId: 'Fleet.UnknownMake' });
      }
      return { id: mockDb().nextId(), makeId, name };
    },
    respond: toModel,
    inUse: (model) => mockDb().cars.some((car) => car.modelId === model.id),
    notFound: 'Fleet.ModelNotFound',
    nameTaken: 'Fleet.ModelNameTaken',
  }),

  ...dictionaryWrites({
    path: '/api/admin/fleet/equipment',
    items: () => mockDb().equipment,
    scope: () => mockDb().equipment,
    create: (name) => ({ id: mockDb().nextId(), name }),
    respond: toEquipment,
    inUse: (item) => mockDb().cars.some((car) => car.equipmentIds.includes(item.id)),
    notFound: 'Fleet.EquipmentNotFound',
    nameTaken: 'Fleet.EquipmentNameTaken',
  }),
];
