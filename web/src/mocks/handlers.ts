import type { RequestHandler } from 'msw';
import { accountExtrasHandlers, authHandlers } from './handlers/auth-handlers';
import { catalogExtrasHandlers, catalogHandlers } from './handlers/catalog-handlers';
import { categoriesHandlers } from './handlers/categories-handlers';
import { dictionariesHandlers } from './handlers/dictionaries-handlers';
import { fleetExtrasHandlers, fleetHandlers } from './handlers/fleet-handlers';
import { reservationExtrasHandlers, reservationsHandlers } from './handlers/reservations-handlers';
import { staffReservationsHandlers } from './handlers/staff-reservations-handlers';
import { staffSearchHandlers } from './handlers/staff-search-handlers';
import { usersHandlers } from './handlers/users-handlers';
import { readJsonSettingDomains } from './http/mock-http';
import { setAuthMocked } from './http/session';

/**
 * Mocked API domains. `true` means the backend does not have the endpoints yet (they are in the draft contract), so
 * they are mocked in development; `false` means the backend has them and the mock serves only tests and work without
 * the backend. When the backend delivers a domain, switch it to `false` (procedure: .plan/README.md). Developers can
 * override the defaults with `localStorage['mocks:domains']`, e.g. `{"reservations": true}`.
 *
 * Order matters: a domain with a fixed path (`/api/staff/cars/summary`) comes before one with a parameter in the same
 * place (`/api/staff/cars/:id`).
 */
export const mockDomains = {
  auth: { mockedByDefault: false, handlers: authHandlers },
  accountExtras: { mockedByDefault: true, handlers: accountExtrasHandlers },
  users: { mockedByDefault: false, handlers: usersHandlers },
  catalogExtras: { mockedByDefault: true, handlers: catalogExtrasHandlers },
  catalog: { mockedByDefault: false, handlers: catalogHandlers },
  reservationExtras: { mockedByDefault: true, handlers: reservationExtrasHandlers },
  reservations: { mockedByDefault: false, handlers: reservationsHandlers },
  staffSearch: { mockedByDefault: true, handlers: staffSearchHandlers },
  staffReservations: { mockedByDefault: false, handlers: staffReservationsHandlers },
  fleetExtras: { mockedByDefault: true, handlers: fleetExtrasHandlers },
  fleet: { mockedByDefault: false, handlers: fleetHandlers },
  dictionaries: { mockedByDefault: false, handlers: dictionariesHandlers },
  categories: { mockedByDefault: false, handlers: categoriesHandlers },
} satisfies Record<string, { mockedByDefault: boolean; handlers: RequestHandler[] }>;

export type MockDomain = keyof typeof mockDomains;

/** Domains mocked in this browser: the defaults with the overrides from localStorage. */
export function enabledMockDomains(): MockDomain[] {
  const overrides = readJsonSettingDomains();
  return (Object.keys(mockDomains) as MockDomain[]).filter(
    (domain) => overrides[domain] ?? mockDomains[domain].mockedByDefault,
  );
}

export function handlersFor(domains: readonly MockDomain[]): RequestHandler[] {
  setAuthMocked(domains.includes('auth'));
  return domains.flatMap((domain) => mockDomains[domain].handlers);
}
