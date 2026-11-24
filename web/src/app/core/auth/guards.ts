import { inject } from '@angular/core';
import { Router, type CanMatchFn, type UrlTree } from '@angular/router';
import { AppPaths } from '../config/app-paths';
import { AuthStore } from './auth-store';
import type { Role } from './current-user';

/** The sign-in page with the URL to come back to. */
function loginTree(router: Router, returnUrl: string): UrlTree {
  return router.createUrlTree([AppPaths.login], { queryParams: { returnUrl } });
}

/** The URL being navigated to, for the return after signing in. */
function attemptedUrl(router: Router): string {
  return router.currentNavigation()?.extractedUrl.toString() ?? router.url;
}

/** Where a signed-in user lands by default: staff in the panel, customers on the home page. */
export function homePathFor(auth: AuthStore): string {
  return auth.isStaff() ? AppPaths.panel : AppPaths.home;
}

/**
 * Only for signed-in users; others go to the sign-in page and come back afterwards. Guards are a convenience: the
 * backend checks the permissions.
 */
export const authGuard: CanMatchFn = () => {
  const auth = inject(AuthStore);
  const router = inject(Router);
  return auth.isAuthenticated() || loginTree(router, attemptedUrl(router));
};

/** Only for guests (sign-in, registration); a signed-in user goes to their home. */
export const guestOnlyGuard: CanMatchFn = () => {
  const auth = inject(AuthStore);
  return auth.isAuthenticated() ? inject(Router).parseUrl(homePathFor(auth)) : true;
};

/** Only for a role; `Staff` also lets administrators in (RB-18). Guests go to the sign-in page. */
export function roleGuard(role: Role): CanMatchFn {
  return () => {
    const auth = inject(AuthStore);
    const router = inject(Router);
    if (!auth.isAuthenticated()) {
      return loginTree(router, attemptedUrl(router));
    }
    return auth.hasRole(role) || router.parseUrl(AppPaths.forbidden);
  };
}
