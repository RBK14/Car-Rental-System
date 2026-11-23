import type { Routes } from '@angular/router';

const placeholder = () => import('@core/layout/placeholder-page').then((m) => m.PlaceholderPage);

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
    loadComponent: placeholder,
    data: { task: 'CRS-24' },
  },
  {
    path: 'samochody/:id',
    title: 'staff.carDetails.title',
    loadComponent: placeholder,
    data: { task: 'CRS-24' },
  },
  {
    path: 'flota',
    title: 'staff.fleet.title',
    loadComponent: placeholder,
    data: { task: 'CRS-24' },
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
