import type { Routes } from '@angular/router';
import { authGuard, guestOnlyGuard, roleGuard } from '@core/auth/guards';
import { environment } from '@env';

const authLayout = () => import('@core/layout/auth-layout').then((m) => m.AuthLayout);
const errorPages = () => import('@core/layout/error-pages');

/**
 * Route map (plan, stage 3): the layouts and guards live here, the screens in the lazy routes of the features. Layouts
 * load lazily too, so a customer never downloads the panel. Guards are a convenience; the backend checks the
 * permissions.
 */
export const routes: Routes = [
  {
    path: 'panel',
    loadComponent: () => import('@core/layout/panel-layout').then((m) => m.PanelLayout),
    canMatch: [roleGuard('Staff')],
    children: [
      {
        path: 'admin',
        canMatch: [roleGuard('Admin')],
        loadChildren: () => import('@features/admin/admin.routes').then((m) => m.adminRoutes),
      },
      {
        path: '',
        loadChildren: () => import('@features/staff/staff.routes').then((m) => m.staffRoutes),
      },
    ],
  },
  {
    path: 'logowanie',
    loadComponent: authLayout,
    canActivate: [guestOnlyGuard],
    loadChildren: () => import('@features/account/account.routes').then((m) => m.loginRoutes),
  },
  {
    path: 'rejestracja',
    loadComponent: authLayout,
    canActivate: [guestOnlyGuard],
    loadChildren: () => import('@features/account/account.routes').then((m) => m.registerRoutes),
  },
  ...(environment.production
    ? []
    : [
        {
          path: '_ds',
          title: 'designSystem.title',
          loadComponent: () =>
            import('@features/design-system/pages/design-system-page').then(
              (m) => m.DesignSystemPage,
            ),
        },
      ]),
  {
    path: '',
    loadComponent: () => import('@core/layout/public-layout').then((m) => m.PublicLayout),
    children: [
      {
        path: 'konto',
        canMatch: [authGuard],
        loadChildren: () => import('@features/account/account.routes').then((m) => m.accountRoutes),
      },
      {
        path: 'rezerwacja',
        canMatch: [authGuard],
        loadChildren: () => import('@features/booking/booking.routes').then((m) => m.bookingRoutes),
      },
      {
        path: 'brak-dostepu',
        title: 'layout.forbidden.title',
        loadComponent: () => errorPages().then((m) => m.ForbiddenPage),
      },
      {
        path: '',
        loadChildren: () => import('@features/public/public.routes').then((m) => m.publicRoutes),
      },
      {
        path: '**',
        title: 'layout.notFound.title',
        loadComponent: () => errorPages().then((m) => m.NotFoundPage),
      },
    ],
  },
];
