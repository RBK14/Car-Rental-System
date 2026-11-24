import { computed, inject, Injectable, signal } from '@angular/core';
import type { LoginRequest, RegisterRequest } from '@api/generated/model';
import { isApiError } from '@shared/util/http/api-error';
import { firstValueFrom } from 'rxjs';
import { AuthApi } from './auth-api';
import { rolesAllow, type CurrentUser, type Role } from './current-user';

export type SessionStatus = 'unknown' | 'authenticated' | 'anonymous';

/**
 * The session: who is signed in. The cookie belongs to the backend; the store only mirrors `GET /api/auth/me`,
 * read at startup (`provideAppInitializer`) and after signing in or out.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly api = inject(AuthApi);

  private readonly currentUser = signal<CurrentUser | null>(null);
  private readonly sessionStatus = signal<SessionStatus>('unknown');

  readonly user = this.currentUser.asReadonly();
  readonly status = this.sessionStatus.asReadonly();
  readonly isAuthenticated = computed(() => this.sessionStatus() === 'authenticated');
  readonly roles = computed(() => this.currentUser()?.roles ?? []);
  /** Staff and administrators work in the panel; customers in the customer area. */
  readonly isStaff = computed(() => rolesAllow(this.roles(), 'Staff'));
  readonly isAdmin = computed(() => this.roles().includes('Admin'));

  hasRole(role: Role): boolean {
    return rolesAllow(this.roles(), role);
  }

  /** Reads the session. A 401 means nobody is signed in; other errors leave the user signed out as well. */
  async refresh(): Promise<void> {
    try {
      this.signIn(await firstValueFrom(this.api.me()));
    } catch (error) {
      this.clear();
      if (!isApiError(error)) {
        throw error;
      }
    }
  }

  /** Signs in; errors (wrong credentials, locked account) are for the form to show. */
  async login(request: LoginRequest): Promise<CurrentUser> {
    const user = await firstValueFrom(this.api.login(request));
    this.signIn(user);
    return user;
  }

  /** Creates a customer account and signs it in (the backend's registration does not start a session). */
  async register(request: RegisterRequest): Promise<CurrentUser> {
    await firstValueFrom(this.api.register(request));
    return this.login({ email: request.email, password: request.password });
  }

  async logout(): Promise<void> {
    try {
      await firstValueFrom(this.api.logout());
    } finally {
      this.clear();
    }
  }

  /** Forgets the user, e.g. when the API answers 401 because the session expired. */
  clear(): void {
    this.currentUser.set(null);
    this.sessionStatus.set('anonymous');
  }

  private signIn(user: CurrentUser): void {
    this.currentUser.set(user);
    this.sessionStatus.set('authenticated');
  }
}
