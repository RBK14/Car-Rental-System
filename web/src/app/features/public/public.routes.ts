import type { Routes } from '@angular/router';

const placeholder = () => import('@core/layout/placeholder-page').then((m) => m.PlaceholderPage);

/** Public area: home page, car catalogue, car details and the terms (CRS-27). */
export const publicRoutes: Routes = [
  { path: '', title: 'public.home.title', loadComponent: placeholder, data: { task: 'CRS-27' } },
  {
    path: 'samochody',
    title: 'public.cars.title',
    loadComponent: placeholder,
    data: { task: 'CRS-27' },
  },
  {
    path: 'samochody/:id',
    title: 'public.carDetails.title',
    loadComponent: placeholder,
    data: { task: 'CRS-27' },
  },
  {
    path: 'regulamin',
    title: 'public.terms.title',
    loadComponent: placeholder,
    data: { task: 'CRS-27' },
  },
];
