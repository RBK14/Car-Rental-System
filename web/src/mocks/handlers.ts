import type { RequestHandler } from 'msw';
import { accountExtrasHandlers, authHandlers } from './handlers/auth-handlers';
import { catalogHandlers } from './handlers/catalog-handlers';
import { fleetHandlers } from './handlers/fleet-handlers';
import { categoriesHandlers } from './handlers/categories-handlers';
import { dictionariesHandlers } from './handlers/dictionaries-handlers';
import { reservationsHandlers } from './handlers/reservations-handlers';
import { staffReservationsHandlers } from './handlers/staff-reservations-handlers';
import { readJsonSettingDomains } from './http/mock-http';
import { setAuthMocked } from './http/session';

/**
 * Mocked API domains. `true` means the backend does not have the endpoints yet, so they are always mocked in
 * development; when the backend delivers a domain, switch it to `false` (or remove it with its handlers, see
 * .plan/README.md). Developers can override the defaults with `localStorage['mocks:domains']`.
 */
export const mockDomains = {
  auth: { mockedByDefault: false, handlers: authHandlers },
  accountExtras: { mockedByDefault: true, handlers: accountExtrasHandlers },
  catalog: { mockedByDefault: true, handlers: catalogHandlers },
  reservations: { mockedByDefault: true, handlers: reservationsHandlers },
  staffReservations: { mockedByDefault: true, handlers: staffReservationsHandlers },
  fleet: { mockedByDefault: true, handlers: fleetHandlers },
  dictionaries: { mockedByDefault: true, handlers: dictionariesHandlers },
  categories: { mockedByDefault: true, handlers: categoriesHandlers },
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
