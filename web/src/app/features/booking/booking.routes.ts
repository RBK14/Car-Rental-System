import type { Routes } from '@angular/router';

const placeholder = () => import('@core/layout/placeholder-page').then((m) => m.PlaceholderPage);

/** Booking process: summary, test payment and confirmation (CRS-17). Signed-in customers only. */
export const bookingRoutes: Routes = [
  {
    path: ':carId',
    title: 'booking.summary.title',
    loadComponent: placeholder,
    data: { task: 'CRS-17' },
  },
  {
    path: 'platnosc/:reservationId',
    title: 'booking.payment.title',
    loadComponent: placeholder,
    data: { task: 'CRS-17' },
  },
];
