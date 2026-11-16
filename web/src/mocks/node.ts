import { setupServer } from 'msw/node';
import { handlersFor, mockDomains, type MockDomain } from './handlers';

/**
 * MSW server for tests: every domain the backend does not have yet. Tests add or override handlers with
 * `mockServer.use(...)`; they are reset after each test.
 */
export const mockServer = setupServer(
  ...handlersFor(
    (Object.keys(mockDomains) as MockDomain[]).filter(
      (domain) => mockDomains[domain].mockedByDefault,
    ),
  ),
);
