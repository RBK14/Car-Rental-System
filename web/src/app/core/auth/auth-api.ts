import { HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { AuthService } from '@api/generated/auth/auth.service';
import type { LoginRequest, RegisterRequest } from '@api/generated/model';
import { map, type Observable } from 'rxjs';
import { REDIRECT_ON_UNAUTHORIZED } from '../http/http-context';
import { toCurrentUser, type CurrentUser } from './current-user';

/**
 * Facade of the account API (`/api/auth`). A 401 of `me` and `login` is an answer, not an expired session, so those
 * requests do not redirect to the sign-in page.
 */
@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly auth = inject(AuthService);
  private readonly noRedirect = () => new HttpContext().set(REDIRECT_ON_UNAUTHORIZED, false);

  me(): Observable<CurrentUser> {
    return this.auth.getCurrentUser({ context: this.noRedirect() }).pipe(map(toCurrentUser));
  }

  login(request: LoginRequest): Observable<CurrentUser> {
    return this.auth.login(request, { context: this.noRedirect() }).pipe(map(toCurrentUser));
  }

  register(request: RegisterRequest): Observable<CurrentUser> {
    return this.auth.register(request).pipe(map(toCurrentUser));
  }

  logout(): Observable<void> {
    return this.auth.logout();
  }
}
