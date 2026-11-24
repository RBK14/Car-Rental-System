import type { Routes } from '@angular/router';

/** Sign-in screen, in the auth layout (CRS-27). */
export const loginRoutes: Routes = [
  {
    path: '',
    title: 'account.login.title',
    loadComponent: () => import('./pages/login-page').then((m) => m.LoginPage),
  },
];

/** Registration screen, in the auth layout (CRS-27). */
export const registerRoutes: Routes = [
  {
    path: '',
    title: 'account.register.title',
    loadComponent: () => import('./pages/register-page').then((m) => m.RegisterPage),
  },
];

/** Account of a signed-in customer: profile and "My reservations" (CRS-17). */
export const accountRoutes: Routes = [
  {
    path: '',
    title: 'account.profile.title',
    loadComponent: () => import('./pages/profile-page').then((m) => m.ProfilePage),
  },
  {
    path: 'rezerwacje',
    title: 'account.reservations.title',
    loadComponent: () => import('./pages/my-reservations-page').then((m) => m.MyReservationsPage),
  },
  {
    path: 'rezerwacje/:id',
    title: 'account.reservationDetails.title',
    loadComponent: () => import('./pages/my-reservation-page').then((m) => m.MyReservationPage),
  },
];
