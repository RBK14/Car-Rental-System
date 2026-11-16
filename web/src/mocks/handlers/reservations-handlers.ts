import type { CreateReservationRequest } from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toReservationDetails, toReservationListItem } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import type { ReservationRecord } from '../db/records';
import { mock, paginate, parseDate, problem, validationProblem } from '../http/mock-http';
import { requestUser } from '../http/session';
import { quote } from '../rules/pricing';
import { ACTIVE_STATUSES, customerActions, isCarFree } from '../rules/reservation-rules';

function ownReservation(id: unknown): ReservationRecord | 'unauthorized' | null {
  const user = requestUser();
  if (!user) {
    return 'unauthorized';
  }
  return (
    mockDb().reservations.find(
      (reservation) => reservation.id === Number(id) && reservation.customerId === user.id,
    ) ?? null
  );
}

const REQUIRED_DRIVER_FIELDS = [
  'firstName',
  'lastName',
  'email',
  'phoneNumber',
  'dateOfBirth',
  'address',
  'drivingLicenceNumber',
  'drivingLicenceIssuedAt',
] as const;

/** Customer side of reservations: create, list own, details, simulated payment, cancel. */
export const reservationsHandlers = [
  mock('post', '/api/reservations', async ({ request }) => {
    const user = requestUser();
    if (!user) {
      return problem(401, 'Identity.Unauthorized');
    }
    const db = mockDb();
    const body = (await request.json()) as Partial<CreateReservationRequest>;

    const missing: Record<string, string> = {};
    for (const field of REQUIRED_DRIVER_FIELDS) {
      if (!body.driver?.[field]) {
        missing[`driver.${field}`] = 'Validation.Required';
      }
    }
    if (Object.keys(missing).length > 0) {
      return validationProblem(missing);
    }

    const startAt = parseDate(body.startAt ?? null);
    const endAt = parseDate(body.endAt ?? null);
    if (!startAt || !endAt || endAt <= startAt) {
      return validationProblem({ endAt: 'Reservations.InvalidPeriod' });
    }

    const car = db.cars.find((item) => item.id === body.carId);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    const now = new Date();
    // Checked again when creating, so a period taken in the meantime is rejected (RB-04).
    if (!isCarFree(car, db.reservations, startAt, endAt, now)) {
      return problem(409, 'Reservations.CarNotAvailable');
    }

    const category = db.categories.find((item) => item.id === car.categoryId)!;
    const price = quote(category.dailyRate, startAt, endAt);
    const reservation: ReservationRecord = {
      id: db.nextId(),
      number: `AUT-${24100 + db.reservations.length}`,
      customerId: user.id,
      carId: car.id,
      startAt,
      endAt,
      ...price,
      status: 'PendingPayment',
      driver: body.driver!,
      notes: null,
      createdAt: now,
      payment: null,
      handovers: [],
      history: [
        {
          event: 'Created',
          fromStatus: null,
          toStatus: 'PendingPayment',
          changedAt: now,
          changedBy: user.id,
          note: null,
        },
      ],
      version: 1,
    };
    db.reservations.push(reservation);

    return HttpResponse.json(toReservationDetails(db, reservation), { status: 201 });
  }),

  mock('get', '/api/reservations', ({ request }) => {
    const user = requestUser();
    if (!user) {
      return problem(401, 'Identity.Unauthorized');
    }
    const db = mockDb();
    const url = new URL(request.url);
    const scope = url.searchParams.get('scope');

    const items = db.reservations
      .filter((reservation) => reservation.customerId === user.id)
      .filter((reservation) => {
        const active = ACTIVE_STATUSES.includes(reservation.status);
        return scope === 'active' ? active : scope === 'history' ? !active : true;
      })
      .sort((a, b) => b.startAt.getTime() - a.startAt.getTime() || b.id - a.id)
      .map((reservation) => toReservationListItem(db, reservation));

    return HttpResponse.json(paginate(items, url));
  }),

  mock('get', '/api/reservations/:id', ({ params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return problem(401, 'Identity.Unauthorized');
    }
    return reservation
      ? HttpResponse.json(toReservationDetails(mockDb(), reservation))
      : problem(404, 'Reservations.NotFound');
  }),

  mock('post', '/api/reservations/:id/payment', ({ request, params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return problem(401, 'Identity.Unauthorized');
    }
    if (!reservation) {
      return problem(404, 'Reservations.NotFound');
    }

    const db = mockDb();
    // Paying again (same key, double click, retry) returns the confirmed reservation unchanged (RB-20, WN-10).
    if (reservation.status === 'Confirmed' && reservation.payment) {
      return HttpResponse.json(toReservationDetails(db, reservation));
    }
    if (!customerActions(reservation).includes('Pay')) {
      return problem(409, 'Reservations.ActionNotAllowed');
    }

    const now = new Date();
    reservation.payment = {
      amount: reservation.totalPrice,
      paidAt: now,
      idempotencyKey: request.headers.get('Idempotency-Key') ?? crypto.randomUUID(),
    };
    reservation.status = 'Confirmed';
    reservation.version++;
    reservation.history.push({
      event: 'Paid',
      fromStatus: 'PendingPayment',
      toStatus: 'Confirmed',
      changedAt: now,
      changedBy: reservation.customerId,
      note: null,
    });

    return HttpResponse.json(toReservationDetails(db, reservation));
  }),

  mock('post', '/api/reservations/:id/cancel', ({ params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return problem(401, 'Identity.Unauthorized');
    }
    if (!reservation) {
      return problem(404, 'Reservations.NotFound');
    }
    if (!customerActions(reservation).includes('Cancel')) {
      return problem(409, 'Reservations.ActionNotAllowed');
    }

    const now = new Date();
    reservation.history.push({
      event: 'Cancelled',
      fromStatus: reservation.status,
      toStatus: 'Cancelled',
      changedAt: now,
      changedBy: reservation.customerId,
      note: null,
    });
    reservation.status = 'Cancelled';
    reservation.version++;

    return HttpResponse.json(toReservationDetails(mockDb(), reservation));
  }),
];
