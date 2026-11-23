import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthStore } from './auth-store';
import { rolesAllow, type Role } from './current-user';
import { authGuard, guestOnlyGuard, roleGuard } from './guards';

@Component({ selector: 'app-test-page', template: 'page' })
class TestPage {}

describe('guards', () => {
  let harness: RouterTestingHarness;

  /** The session the guards read; `null` for a guest. Reading it from the API is tested in AuthStore. */
  function session(roles: readonly Role[] | null): Partial<AuthStore> {
    return {
      isAuthenticated: () => roles !== null,
      isStaff: () => rolesAllow(roles ?? [], 'Staff'),
      hasRole: (role: Role) => rolesAllow(roles ?? [], role),
    } as Partial<AuthStore>;
  }

  async function setup(roles: readonly Role[] | null) {
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthStore, useValue: session(roles) },
        provideRouter([
          { path: 'logowanie', canMatch: [guestOnlyGuard], component: TestPage },
          { path: 'konto', canMatch: [authGuard], component: TestPage },
          {
            path: 'panel',
            canMatch: [roleGuard('Staff')],
            children: [
              { path: 'admin', canMatch: [roleGuard('Admin')], component: TestPage },
              { path: '', component: TestPage },
            ],
          },
          { path: 'brak-dostepu', component: TestPage },
          { path: '', component: TestPage },
        ]),
      ],
    });
    harness = await RouterTestingHarness.create();
  }

  async function urlAfterOpening(url: string): Promise<string> {
    await harness.navigateByUrl(url);
    return TestBed.inject(Router).url;
  }

  it('sends guests to the sign-in page with the URL to come back to', async () => {
    await setup(null);

    expect(await urlAfterOpening('/konto')).toBe('/logowanie?returnUrl=%2Fkonto');
    expect(await urlAfterOpening('/panel')).toBe('/logowanie?returnUrl=%2Fpanel');
    expect(await urlAfterOpening('/logowanie')).toBe('/logowanie');
  });

  it('lets customers into their account but not into the panel', async () => {
    await setup(['Customer']);

    expect(await urlAfterOpening('/konto')).toBe('/konto');
    expect(await urlAfterOpening('/panel')).toBe('/brak-dostepu');
    expect(await urlAfterOpening('/logowanie')).toBe('/');
  });

  it('lets staff into the panel but not into its administration', async () => {
    await setup(['Staff']);

    expect(await urlAfterOpening('/panel')).toBe('/panel');
    expect(await urlAfterOpening('/panel/admin')).toBe('/brak-dostepu');
    expect(await urlAfterOpening('/logowanie')).toBe('/panel');
  });

  it('lets administrators everywhere in the panel (RB-18)', async () => {
    await setup(['Admin']);

    expect(await urlAfterOpening('/panel')).toBe('/panel');
    expect(await urlAfterOpening('/panel/admin')).toBe('/panel/admin');
  });
});
