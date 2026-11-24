import type { Routes } from '@angular/router';

import { unsavedChangesGuard } from './data-access/unsaved-changes-guard';

const fleetCarPage = () => import('./pages/fleet-car-page').then((m) => m.FleetCarPage);
const reservationsPage = () => import('./pages/reservations-page').then((m) => m.ReservationsPage);
const handoverPage = () => import('./pages/handover-page').then((m) => m.HandoverPage);

/** Staff panel: dashboard, reservations, issues and returns, customers (CRS-22) and the fleet (CRS-24). */
export const staffRoutes: Routes = [
  {
    path: '',
    title: 'staff.dashboard.title',
    loadComponent: () => import('./pages/dashboard-page').then((m) => m.DashboardPage),
  },
  {
    path: 'rezerwacje',
    title: 'staff.reservations.title',
    loadComponent: reservationsPage,
    data: { view: 'all' },
  },
  {
    path: 'rezerwacje/:id',
    title: 'staff.reservationDetails.title',
    loadComponent: () =>
      import('./pages/reservation-details-page').then((m) => m.ReservationDetailsPage),
  },
  {
    path: 'rezerwacje/:id/wydanie',
    title: 'staff.handover.issue.pageTitle',
    loadComponent: handoverPage,
    data: { kind: 'issue' },
  },
  {
    path: 'rezerwacje/:id/zwrot',
    title: 'staff.handover.return.pageTitle',
    loadComponent: handoverPage,
    data: { kind: 'return' },
  },
  {
    path: 'wydania',
    title: 'staff.issues.title',
    loadComponent: reservationsPage,
    data: { view: 'issues' },
  },
  {
    path: 'zwroty',
    title: 'staff.returns.title',
    loadComponent: reservationsPage,
    data: { view: 'returns' },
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
    loadComponent: () => import('./pages/customers-page').then((m) => m.CustomersPage),
  },
  {
    path: 'klienci/:id',
    title: 'staff.customerDetails.title',
    loadComponent: () => import('./pages/customer-details-page').then((m) => m.CustomerDetailsPage),
  },
];
