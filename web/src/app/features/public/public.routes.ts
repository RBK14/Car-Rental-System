import type { Routes } from '@angular/router';
import { CatalogStore } from './data-access/catalog-store';

/** Public area: home page, car catalogue, car details and the terms (CRS-27). */
export const publicRoutes: Routes = [
  {
    path: '',
    providers: [CatalogStore],
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'public.home.title',
        loadComponent: () => import('./pages/home-page').then((m) => m.HomePage),
      },
      {
        path: 'samochody',
        title: 'public.cars.title',
        loadComponent: () => import('./pages/cars-page').then((m) => m.CarsPage),
      },
      {
        path: 'samochody/:id',
        title: 'public.carDetails.title',
        loadComponent: () => import('./pages/car-details-page').then((m) => m.CarDetailsPage),
      },
      {
        path: 'regulamin',
        title: 'public.terms.title',
        loadComponent: () => import('./pages/terms-page').then((m) => m.TermsPage),
      },
    ],
  },
];
