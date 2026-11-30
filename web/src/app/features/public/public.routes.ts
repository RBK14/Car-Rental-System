import type { Routes } from '@angular/router';
import { CatalogStore } from './data-access/catalog-store';

/** Public area: home page, the fleet, the search of free cars (booking), car details and the terms (CRS-27). */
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
        path: 'zarezerwuj',
        title: 'public.cars.title',
        loadComponent: () => import('./pages/book-page').then((m) => m.BookPage),
      },
      {
        path: 'samochody',
        title: 'public.fleet.title',
        loadComponent: () => import('./pages/fleet-page').then((m) => m.FleetPage),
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
