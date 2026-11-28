import type { CustomerDetailsResponse, CustomerListItem } from '@api/generated/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import type { UserRecord } from '../db/records';
import { includesText, mock, paginate, problem, sortBy } from '../http/mock-http';
import { priceOf } from '../rules/reservation-rules';

/** Every reservation of the customer counts, cancelled ones too; the latest is the last one made (CRS-113). */
function toCustomerListItem(user: UserRecord): CustomerListItem {
  const reservations = mockDb().reservations.filter(
    (reservation) => reservation.customerId === user.id,
  );
  const last = Math.max(...reservations.map((reservation) => reservation.createdAt.getTime()));
  return {
    id: user.id,
    firstName: user.firstName,
    lastName: user.lastName,
    email: user.email,
    phoneNumber: user.phoneNumber,
    reservationCount: reservations.length,
    lastReservationAt: reservations.length > 0 ? new Date(last).toISOString() : null,
  };
}

/** Customers for staff (`/api/staff/customers`), as in the backend. */
export const customersHandlers = [
  mock('get', '/api/staff/customers', ({ request }) => {
    const url = new URL(request.url);
    const search = url.searchParams.get('search');
    const customers = mockDb()
      .users.filter((user) => user.roles.includes('Customer'))
      .filter((user) =>
        includesText([user.firstName, user.lastName, user.email, user.phoneNumber], search),
      );
    const sorted = sortBy(
      customers,
      url.searchParams.get('sort'),
      {
        lastName: (user) => user.lastName,
        firstName: (user) => user.firstName,
        email: (user) => user.email,
      },
      'lastName,firstName',
    );
    return HttpResponse.json(paginate(sorted.map(toCustomerListItem), url));
  }),

  mock('get', '/api/staff/customers/:id', ({ params }) => {
    const db = mockDb();
    const user = db.users.find(
      (item) => item.id === Number(params['id']) && item.roles.includes('Customer'),
    );
    if (!user) {
      return problem(404, 'Identity.CustomerNotFound');
    }
    const body: CustomerDetailsResponse = {
      ...toCustomerListItem(user),
      reservations: db.reservations
        .filter((reservation) => reservation.customerId === user.id)
        .sort((a, b) => b.startAt.getTime() - a.startAt.getTime())
        .map((reservation) => ({
          id: reservation.id,
          number: reservation.number,
          status: reservation.status,
          startAt: reservation.startAt.toISOString(),
          endAt: reservation.endAt.toISOString(),
          totalPrice: priceOf(reservation).totalPrice,
        })),
    };
    return HttpResponse.json(body);
  }),
];
