import { setupServer } from 'msw/node';
import { handlersFor, mockDomains, type MockDomain } from './handlers';

/**
 * MSW server for tests: tests never reach the backend, so every domain is mocked except auth, whose mock would require
 * signing in first (the other mocks then act as a fixed user, see `mocks:user-id`). Tests add or override handlers
 * with `mockServer.use(...)`; they are reset after each test.
 */
export const mockServer = setupServer(
  ...handlersFor((Object.keys(mockDomains) as MockDomain[]).filter((domain) => domain !== 'auth')),
);
