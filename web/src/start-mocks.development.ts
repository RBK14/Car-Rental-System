import { environment } from '@env';

/** Starts the API mocks before the app boots, so the first requests are already intercepted. */
export async function startMocks(): Promise<void> {
  if (!environment.mocks) {
    return;
  }
  const { startMockServiceWorker } = await import('./mocks/browser');
  await startMockServiceWorker();
}
