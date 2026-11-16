import { resetMockDb } from '../mocks/db/mock-db';
import { mockServer } from '../mocks/node';

// Every test file gets the mocked API; a request nobody handles fails the test instead of hanging.
beforeAll(() => mockServer.listen({ onUnhandledFrame: 'error' }));
afterEach(() => {
  mockServer.resetHandlers();
  resetMockDb();
});
afterAll(() => mockServer.close());
