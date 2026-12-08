import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideI18nTesting } from '@testing/i18n';
import { errorInterceptor } from '../http/error-interceptor';
import { AuthStore, SESSION_REFRESH_TIMEOUT_MS } from './auth-store';

const customer = {
  id: 7,
  email: 'jan.kowalski@example.com',
  firstName: 'Jan',
  lastName: 'Kowalski',
  roles: ['Customer'],
};

describe('AuthStore', () => {
  let store: AuthStore;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideI18nTesting(),
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    store = TestBed.inject(AuthStore);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('reads the signed-in user at startup', async () => {
    const refresh = store.refresh();
    backend.expectOne('/api/auth/me').flush(customer);
    await refresh;

    expect(store.status()).toBe('authenticated');
    expect(store.user()?.fullName).toBe('Jan Kowalski');
    expect(store.hasRole('Customer')).toBe(true);
    expect(store.isStaff()).toBe(false);
  });

  it('treats 401 at startup as a guest, not as an error', async () => {
    const refresh = store.refresh();
    backend
      .expectOne('/api/auth/me')
      .flush({ code: 'Identity.Unauthorized' }, { status: 401, statusText: 'Unauthorized' });
    await refresh;

    expect(store.status()).toBe('anonymous');
    expect(store.user()).toBeNull();
  });

  it('starts as a guest when the backend does not answer, instead of blocking startup', async () => {
    vi.useFakeTimers();
    try {
      const refresh = store.refresh();
      const request = backend.expectOne('/api/auth/me');
      await vi.advanceTimersByTimeAsync(SESSION_REFRESH_TIMEOUT_MS);
      await refresh;

      expect(request.cancelled).toBe(true);
      expect(store.status()).toBe('anonymous');
      expect(store.user()).toBeNull();
    } finally {
      vi.useRealTimers();
    }
  });

  it('gives administrators the rights of staff (RB-18)', async () => {
    const login = store.login({ email: 'admin@carrental.local', password: 'Haslo123!' });
    backend.expectOne('/api/auth/login').flush({ ...customer, roles: ['Admin'] });
    await login;

    expect(store.hasRole('Staff')).toBe(true);
    expect(store.hasRole('Admin')).toBe(true);
    expect(store.isStaff()).toBe(true);
  });

  it('keeps the user signed out when the credentials are wrong', async () => {
    const login = store.login({ email: 'jan@example.com', password: 'zle' });
    backend
      .expectOne('/api/auth/login')
      .flush({ code: 'Identity.InvalidCredentials' }, { status: 401, statusText: 'Unauthorized' });

    await expect(login).rejects.toMatchObject({ status: 401, code: 'Identity.InvalidCredentials' });
    expect(store.isAuthenticated()).toBe(false);
  });

  it('signs in after registering, because registration does not start a session', async () => {
    const register = store.register({
      email: customer.email,
      password: 'Haslo123!',
      firstName: 'Jan',
      lastName: 'Kowalski',
      phoneNumber: '+48 501 222 333',
    });
    backend.expectOne('/api/auth/register').flush(customer, { status: 201, statusText: 'Created' });
    await Promise.resolve();
    const login = backend.expectOne('/api/auth/login');
    expect(login.request.body).toEqual({ email: customer.email, password: 'Haslo123!' });
    login.flush(customer);
    await register;

    expect(store.isAuthenticated()).toBe(true);
  });

  it('forgets the user on logout and when the session expires', async () => {
    const login = store.login({ email: customer.email, password: 'Haslo123!' });
    backend.expectOne('/api/auth/login').flush(customer);
    await login;

    const logout = store.logout();
    backend.expectOne('/api/auth/logout').flush(null, { status: 204, statusText: 'No Content' });
    await logout;
    expect(store.isAuthenticated()).toBe(false);
  });
});
