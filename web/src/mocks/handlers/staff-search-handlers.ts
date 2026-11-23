import type { StaffSearchResponse } from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toCarResponse, toCustomer, toStaffReservationListItem } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import { includesText, mock, validationProblem } from '../http/mock-http';

/** Global search of the panel: a few reservations, customers and cars (draft, no backend task yet). */
export const staffSearchHandlers = [
  mock('get', '/api/staff/search', ({ request }) => {
    const db = mockDb();
    const q = new URL(request.url).searchParams.get('q')?.trim() ?? '';
    if (!q) {
      return validationProblem({ q: 'Validation.Required' });
    }
    const body: StaffSearchResponse = {
      reservations: db.reservations
        .filter((r) => includesText([r.number], q))
        .slice(0, 5)
        .map((r) => toStaffReservationListItem(db, r)),
      customers: db.users
        .filter(
          (u) =>
            u.roles.includes('Customer') &&
            includesText([u.firstName, u.lastName, u.email, u.phoneNumber], q),
        )
        .slice(0, 5)
        .map(toCustomer),
      cars: db.cars
        .map((car) => toCarResponse(db, car))
        .filter((car) => includesText([car.registrationNumber, car.make, car.model], q))
        .slice(0, 5),
    };
    return HttpResponse.json(body);
  }),
];
