import { HttpContextToken, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { ApiError } from '@shared/util/http/api-error';
import { catchError, throwError } from 'rxjs';
import { AppPaths } from '../config/app-paths';
import { ErrorNotifier } from '../error/error-notifier';
import { isApiRequest } from './api-request';

/**
 * Set to `false` for requests whose 401 is an expected answer rather than an expired session (e.g. reading the
 * current user at startup), so the interceptor does not redirect to the sign-in page.
 */
export const REDIRECT_ON_UNAUTHORIZED = new HttpContextToken<boolean>(() => true);

/**
 * Whether the error interceptor already reacted to an error with this status (redirect or notification), so the
 * global error handler does not notify about it again.
 */
export function isHandledByErrorInterceptor(status: number): boolean {
  return status === 0 || status === 401 || status === 403 || status >= 500;
}

/**
 * Turns failed API responses into {@link ApiError} and handles the errors no screen can handle better:
 * 401 → sign-in page with a return URL, 403 → forbidden page, no connection or 5xx → notification.
 * Other errors (400, 404, 409) are rethrown for the caller, which knows what they mean on its screen.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  if (!isApiRequest(request.url)) {
    return next(request);
  }

  const router = inject(Router);
  const notifier = inject(ErrorNotifier);
  const messages = inject(ErrorMessages);

  return next(request).pipe(
    catchError((response: unknown) => {
      if (!(response instanceof HttpErrorResponse)) {
        return throwError(() => response);
      }

      const error = ApiError.fromHttpError(response);

      if (error.status === 401) {
        if (request.context.get(REDIRECT_ON_UNAUTHORIZED)) {
          redirectToLogin(router);
        }
      } else if (error.status === 403) {
        void router.navigateByUrl(AppPaths.forbidden);
      } else if (isHandledByErrorInterceptor(error.status)) {
        notifier.error(messages.message(error.code));
      }

      return throwError(() => error);
    }),
  );
};

function redirectToLogin(router: Router): void {
  const returnUrl = router.url;
  if (returnUrl.startsWith(AppPaths.login)) {
    return;
  }

  void router.navigate([AppPaths.login], { queryParams: { returnUrl } });
}
