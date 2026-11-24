import { setupWorker } from 'msw/browser';
import { enabledMockDomains, handlersFor } from './handlers';

/** Starts Mock Service Worker in the browser; requests to domains that are not mocked go to the backend. */
export async function startMockServiceWorker(): Promise<void> {
  const domains = enabledMockDomains();
  const worker = setupWorker(...handlersFor(domains));
  await worker.start({ onUnhandledFrame: 'bypass', quiet: true });
  console.info(`[mocks] Mocked API domains: ${domains.join(', ') || 'none'}`);
}
