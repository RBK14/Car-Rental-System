import { environment } from '@env';

/** Whether the request goes to our backend (relative `/api/...` URLs), as opposed to third-party or static files. */
export function isApiRequest(url: string): boolean {
  const base = environment.apiBaseUrl;
  return url === base || url.startsWith(`${base}/`) || url.startsWith(`${base}?`);
}
