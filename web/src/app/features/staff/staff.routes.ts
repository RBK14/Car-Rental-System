import type { Routes } from '@angular/router';

import { unsavedChangesGuard } from './data-access/unsaved-changes-guard';

const placeholder = () => import('@core/layout/placeholder-page').then((m) => m.PlaceholderPage);
const fleetCarPage = () => import('./pages/fleet-car-page').then((m) => m.FleetCarPage);

/** Staff panel: dashboard, reservations, issues and returns, customers (CRS-22) and the fleet (CRS-24). */
export const staffRoutes: Routes = [
  {
    path: '',
    title: 'staff.dashboard.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
  {
    path: 'rezerwacje',
    title: 'staff.reservations.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
  {
    path: 'rezerwacje/:id',
    title: 'staff.reservationDetails.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
  {
    path: 'wydania',
    title: 'staff.issues.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
  {
    path: 'zwroty',
    title: 'staff.returns.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
  {
    path: 'samochody',
    title: 'staff.cars.title',
    loadComponent: () => import('./pages/fleet-cars-page').then((m) => m.FleetCarsPage),
  },
  { path: 'samochody/:id', redirectTo: 'flota/:id' },
  { path: 'flota', pathMatch: 'full', redirectTo: 'flota/nowy' },
  {
    path: 'flota/nowy',
    title: 'staff.fleet.newTitle',
    loadComponent: fleetCarPage,
    canDeactivate: [unsavedChangesGuard],
  },
  {
    path: 'flota/:id',
    title: 'staff.fleet.editTitle',
    loadComponent: fleetCarPage,
    canDeactivate: [unsavedChangesGuard],
  },
  {
    path: 'klienci',
    title: 'staff.customers.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
  {
    path: 'klienci/:id',
    title: 'staff.customerDetails.title',
    loadComponent: placeholder,
    data: { task: 'CRS-22' },
  },
];
