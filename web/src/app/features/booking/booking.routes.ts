import type { Routes } from '@angular/router';
import { BookingStore } from './data-access/booking-store';

/** Booking process: summary, test payment and confirmation (CRS-17). Signed-in customers only. */
export const bookingRoutes: Routes = [
  {
    path: '',
    providers: [BookingStore],
    children: [
      {
        path: 'platnosc/:reservationId',
        title: 'booking.payment.title',
        loadComponent: () => import('./pages/payment-page').then((m) => m.PaymentPage),
      },
      {
        path: ':carId',
        title: 'booking.summary.title',
        loadComponent: () =>
          import('./pages/booking-summary-page').then((m) => m.BookingSummaryPage),
      },
    ],
  },
];
