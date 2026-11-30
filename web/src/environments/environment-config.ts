/** Settings that differ between builds; `environment.ts` is swapped for `environment.development.ts` in development. */
export interface EnvironmentConfig {
  readonly production: boolean;
  /** Path prefix of the backend API; the dev server proxies it to the API (`proxy.conf.json`). */
  readonly apiBaseUrl: string;
}
