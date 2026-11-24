import { HttpContextToken } from '@angular/common/http';

/**
 * Set to `false` for requests whose 401 is an expected answer rather than an expired session (e.g. reading the
 * current user at startup), so the interceptor does not redirect to the sign-in page.
 */
export const REDIRECT_ON_UNAUTHORIZED = new HttpContextToken<boolean>(() => true);
