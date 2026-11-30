import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthStore } from '@core/auth/auth-store';
import { rolesAllow, type Role } from '@core/auth/current-user';
import { provideI18nTesting } from '@testing/i18n';
import { screen } from '@testing-library/angular';
import { routes } from './app.routes';

describe('route map', () => {
  async function open(url: string, roles: readonly Role[] | null = null) {
    const user = roles && {
      id: 1,
      email: 'anna.nowak@example.com',
      firstName: 'Anna',
      lastName: 'Nowak',
      fullName: 'Anna Nowak',
      roles,
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(),
        provideI18nTesting(),
        {
          provide: AuthStore,
          useValue: {
            user: () => user,
            isAuthenticated: () => roles !== null,
            isStaff: () => rolesAllow(roles ?? [], 'Staff'),
            isAdmin: () => (roles ?? []).includes('Admin'),
            hasRole: (role: Role) => rolesAllow(roles ?? [], role),
          },
        },
      ],
    });
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    return TestBed.inject(Router).url;
  }

  it('shows the public screens in the public layout', async () => {
    expect(await open('/zarezerwuj')).toBe('/zarezerwuj');

    expect(screen.getByRole('navigation', { name: 'Nawigacja główna' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Dostępne samochody' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Przejdź do treści' })).toBeInTheDocument();
  });

  it('shows the sign-in screen in the auth layout', async () => {
    expect(await open('/logowanie')).toBe('/logowanie');

    expect(screen.getByRole('heading', { name: 'Zaloguj się' })).toBeInTheDocument();
    expect(screen.getByText('Twoja podróż zaczyna się tutaj')).toBeInTheDocument();
  });

  it('shows the panel with the administration only to administrators', async () => {
    expect(await open('/panel', ['Staff'])).toBe('/panel');
    expect(screen.getByRole('navigation', { name: 'Menu panelu' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Słowniki' })).not.toBeInTheDocument();
  });

  it('shows the administration links to administrators', async () => {
    expect(await open('/panel/admin/slowniki', ['Admin'])).toBe('/panel/admin/slowniki');
    expect(screen.getByRole('link', { name: 'Słowniki' })).toHaveAttribute('aria-current', 'page');
  });

  it('shows 404 for unknown URLs', async () => {
    await open('/nie-ma-takiej-strony');

    expect(screen.getByRole('heading', { name: 'Nie znaleziono strony' })).toBeInTheDocument();
  });
});
