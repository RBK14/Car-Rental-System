import type { Routes } from '@angular/router';

const placeholder = () => import('@core/layout/placeholder-page').then((m) => m.PlaceholderPage);

/** Sign-in screen, in the auth layout (CRS-27). */
export const loginRoutes: Routes = [
  { path: '', title: 'account.login.title', loadComponent: placeholder, data: { task: 'CRS-27' } },
];

/** Registration screen, in the auth layout (CRS-27). */
export const registerRoutes: Routes = [
  {
    path: '',
    title: 'account.register.title',
    loadComponent: placeholder,
    data: { task: 'CRS-27' },
  },
];

/** Account of a signed-in customer: profile and "My reservations" (CRS-17). */
export const accountRoutes: Routes = [
  {
    path: '',
    title: 'account.profile.title',
    loadComponent: placeholder,
    data: { task: 'CRS-17' },
  },
  {
    path: 'rezerwacje',
    title: 'account.reservations.title',
    loadComponent: placeholder,
    data: { task: 'CRS-17' },
  },
  {
    path: 'rezerwacje/:id',
    title: 'account.reservationDetails.title',
    loadComponent: placeholder,
    data: { task: 'CRS-17' },
  },
];
