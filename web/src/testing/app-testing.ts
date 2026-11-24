import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { DEFAULT_CURRENCY_CODE, LOCALE_ID, signal, type Provider } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthStore } from '@core/auth/auth-store';
import { rolesAllow, type CurrentUser, type Role } from '@core/auth/current-user';
import { errorInterceptor } from '@core/http/error-interceptor';
import { routes } from '../app/app.routes';
import { provideI18nTesting } from './i18n';

const DAY = 24 * 60 * 60 * 1000;

/** Business date (`yyyy-MM-dd`) a number of days from now, for periods the mocks accept as future. */
export function dateInDays(days: number): string {
  return new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Warsaw' }).format(
    new Date(Date.now() + days * DAY),
  );
}

/** URL moment (`2026-11-20T10:00`) a number of days from now at 10:00. */
export function momentInDays(days: number, time = '10:00'): string {
  return `${dateInDays(days)}T${time}`;
}

export const TEST_USERS = {
  customer: {
    id: 1001,
    email: 'jan.kowalski@example.com',
    firstName: 'Jan',
    lastName: 'Kowalski',
    phoneNumber: '+48 501 222 333',
  },
  staff: {
    id: 2001,
    email: 'ewa.pracownik@example.com',
    firstName: 'Ewa',
    lastName: 'Pracownik',
    phoneNumber: null,
  },
  admin: {
    id: 3001,
    email: 'adam.admin@example.com',
    firstName: 'Adam',
    lastName: 'Admin',
    phoneNumber: null,
  },
} as const;

/**
 * A session for tests without the auth API: `null` is a guest. `login` and `register` sign the user in as a customer
 * unless a test replaces them.
 */
export function fakeAuthStore(
  roles: readonly Role[] | null,
  user: (typeof TEST_USERS)[keyof typeof TEST_USERS] = roles?.includes('Admin')
    ? TEST_USERS.admin
    : roles?.includes('Staff')
      ? TEST_USERS.staff
      : TEST_USERS.customer,
) {
  const current = signal<CurrentUser | null>(
    roles && { ...user, fullName: `${user.firstName} ${user.lastName}`, roles },
  );
  const roleList = () => current()?.roles ?? [];
  return {
    user: current.asReadonly(),
    isAuthenticated: () => current() !== null,
    isStaff: () => rolesAllow(roleList(), 'Staff'),
    isAdmin: () => roleList().includes('Admin'),
    roles: roleList,
    hasRole: (role: Role) => rolesAllow(roleList(), role),
    refresh: vi.fn(async () => undefined),
    login: vi.fn(async () => {
      const signedIn = {
        ...user,
        fullName: `${user.firstName} ${user.lastName}`,
        roles: ['Customer' as Role],
      };
      current.set(signedIn);
      return signedIn;
    }),
    register: vi.fn(async () => {
      const signedIn = {
        ...user,
        fullName: `${user.firstName} ${user.lastName}`,
        roles: ['Customer' as Role],
      };
      current.set(signedIn);
      return signedIn;
    }),
    logout: vi.fn(async () => current.set(null)),
    clear: () => current.set(null),
  };
}

export type FakeAuthStore = ReturnType<typeof fakeAuthStore>;

/**
 * Opens a URL of the real route map with the mocked API (MSW), the real texts and a fake session, like a user
 * would; returns the router and the session to assert on.
 */
export async function openApp(
  url: string,
  options: { roles?: readonly Role[] | null; providers?: Provider[] } = {},
) {
  const auth = fakeAuthStore(options.roles === undefined ? null : options.roles);
  TestBed.configureTestingModule({
    providers: [
      provideRouter(routes, withComponentInputBinding()),
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideI18nTesting(),
      { provide: LOCALE_ID, useValue: 'pl' },
      { provide: DEFAULT_CURRENCY_CODE, useValue: 'PLN' },
      { provide: AuthStore, useValue: auth },
      ...(options.providers ?? []),
    ],
  });
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  return { harness, auth, router: TestBed.inject(Router) };
}
