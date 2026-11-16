import { HttpInterceptorFn } from '@angular/common/http';
import { isApiRequest } from './api-request';

/**
 * Sends the session cookie with API requests. Same-origin requests send it anyway; the flag keeps the session working
 * when the API is served from another origin.
 */
export const credentialsInterceptor: HttpInterceptorFn = (request, next) =>
  next(isApiRequest(request.url) ? request.clone({ withCredentials: true }) : request);
