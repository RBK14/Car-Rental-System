import type { RequestHandler } from 'msw';
import { accountExtrasHandlers, authHandlers } from './handlers/auth-handlers';
import { catalogExtrasHandlers, catalogHandlers } from './handlers/catalog-handlers';
import { categoriesHandlers } from './handlers/categories-handlers';
import { customersHandlers } from './handlers/customers-handlers';
import { dictionariesHandlers } from './handlers/dictionaries-handlers';
import { fleetExtrasHandlers, fleetHandlers } from './handlers/fleet-handlers';
import { reservationExtrasHandlers, reservationsHandlers } from './handlers/reservations-handlers';
import { staffReservationsHandlers } from './handlers/staff-reservations-handlers';
import { usersHandlers } from './handlers/users-handlers';
import { setAuthMocked } from './http/session';

/**
 * The backend's API as test fixtures, by domain. The application always talks to the real backend; these handlers
 * only answer the requests of tests (`node.ts`), with the shapes and error codes of `openapi.json`.
 *
 * Order matters: a domain with a fixed path (`/api/staff/cars/summary`) comes before one with a parameter in the same
 * place (`/api/staff/cars/:id`).
 */
export const mockDomains = {
  auth: authHandlers,
  accountExtras: accountExtrasHandlers,
  users: usersHandlers,
  catalogExtras: catalogExtrasHandlers,
  catalog: catalogHandlers,
  reservationExtras: reservationExtrasHandlers,
  reservations: reservationsHandlers,
  staffReservations: staffReservationsHandlers,
  customers: customersHandlers,
  fleetExtras: fleetExtrasHandlers,
  fleet: fleetHandlers,
  dictionaries: dictionariesHandlers,
  categories: categoriesHandlers,
} satisfies Record<string, RequestHandler[]>;

export type MockDomain = keyof typeof mockDomains;

export function handlersFor(domains: readonly MockDomain[]): RequestHandler[] {
  setAuthMocked(domains.includes('auth'));
  return domains.flatMap((domain) => mockDomains[domain]);
}
