import type {
  CreateReservationRequest,
  ReservationGroup,
  ReservationGroupCounts,
} from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toReservationDetails, toReservationListItem } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import { historyEntry, type ReservationRecord } from '../db/records';
import { mock, paginate, parseDate, problem, sortBy, validationProblem } from '../http/mock-http';
import { requestUser } from '../http/session';
import { balanceOf, customerActions, GROUP_STATUSES, hasOverlap } from '../rules/reservation-rules';

const unauthorized = () => problem(401, 'Identity.Unauthorized');

/** The reservation of the signed-in customer; others' reservations are "not found" (WN-05). */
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

/** Customer side of reservations (CRS-11, CRS-105, CRS-112). */
export const reservationsHandlers = [
  mock('post', '/api/reservations', async ({ request }) => {
    const user = requestUser();
    if (!user) {
      return unauthorized();
    }
    const db = mockDb();
    const body = (await request.json()) as Partial<CreateReservationRequest>;

    const startAt = parseDate(body.startAt ?? null);
    const endAt = parseDate(body.endAt ?? null);
    const errors: Record<string, string> = {};
    if (!startAt || !endAt || endAt <= startAt) {
      errors['endAt'] = 'Reservations.InvalidEndAt';
    }
    if (body.termsAccepted !== true) {
      errors['termsAccepted'] = 'Reservations.TermsNotAccepted';
    }
    if (Object.keys(errors).length > 0) {
      return validationProblem(errors);
    }

    const car = db.cars.find((item) => item.id === body.carId);
    if (!car) {
      return problem(404, 'Fleet.CarNotFound');
    }
    if (car.status !== 'Available') {
      return problem(409, 'Reservations.CarUnavailable');
    }
    const now = new Date();
    // Checked again when creating, so a period taken in the meantime is rejected (RB-04).
    if (hasOverlap(car.id, db.reservations, startAt!, endAt!, now)) {
      return problem(409, 'Reservations.Overlap');
    }

    const category = db.categories.find((item) => item.id === car.categoryId)!;
    const reservation: ReservationRecord = {
      id: db.nextId(),
      number: db.nextReservationNumber(now),
      customerId: user.id,
      carId: car.id,
      startAt: startAt!,
      endAt: endAt!,
      dailyRate: category.dailyRate,
      penaltyAmount: 0,
      penaltyReason: null,
      status: 'PendingPayment',
      notes: null,
      createdAt: now,
      payments: [],
      handovers: [],
      history: [
        historyEntry({
          event: 'Created',
          toStatus: 'PendingPayment',
          changedAt: now,
          changedBy: user.id,
        }),
      ],
      version: 1,
    };
    db.reservations.push(reservation);

    return HttpResponse.json(toReservationDetails(db, reservation), { status: 201 });
  }),

  mock('get', '/api/reservations/mine/counts', () => {
    const user = requestUser();
    if (!user) {
      return unauthorized();
    }
    const own = mockDb().reservations.filter((reservation) => reservation.customerId === user.id);
    const count = (group: ReservationGroup) =>
      own.filter((reservation) => GROUP_STATUSES[group].includes(reservation.status)).length;
    const body: ReservationGroupCounts = {
      active: count('Active'),
      history: count('History'),
      cancelled: count('Cancelled'),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/reservations/mine', ({ request }) => {
    const user = requestUser();
    if (!user) {
      return unauthorized();
    }
    const db = mockDb();
    const url = new URL(request.url);
    const group = url.searchParams.get('group') as ReservationGroup | null;
    const statuses = url.searchParams.getAll('status');

    const items = db.reservations
      .filter((reservation) => reservation.customerId === user.id)
      .filter((reservation) => !group || GROUP_STATUSES[group]?.includes(reservation.status))
      .filter((reservation) => statuses.length === 0 || statuses.includes(reservation.status));

    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      { startAt: (r) => r.startAt, createdAt: (r) => r.createdAt },
      '-startAt',
    );
    return HttpResponse.json(
      paginate(
        sorted.map((reservation) => toReservationListItem(db, reservation)),
        url,
      ),
    );
  }),

  mock('get', '/api/reservations/:id', ({ params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return unauthorized();
    }
    return reservation
      ? HttpResponse.json(toReservationDetails(mockDb(), reservation))
      : problem(404, 'Reservations.NotFound');
  }),

  mock('post', '/api/reservations/:id/pay', ({ params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return unauthorized();
    }
    if (!reservation) {
      return problem(404, 'Reservations.NotFound');
    }

    const db = mockDb();
    const balance = balanceOf(reservation);
    // Balance 0: nothing to pay, the same response again (RB-20, WN-10).
    if (balance <= 0) {
      return HttpResponse.json(toReservationDetails(db, reservation));
    }
    if (!customerActions(reservation).includes('Pay')) {
      return problem(409, 'Reservations.InvalidTransition');
    }

    const now = new Date();
    reservation.payments.push({ amount: balance, paidAt: now });
    const confirms = reservation.status === 'PendingPayment';
    reservation.history.push(
      historyEntry({
        event: 'Paid',
        fromStatus: confirms ? 'PendingPayment' : null,
        toStatus: confirms ? 'Confirmed' : null,
        changedAt: now,
        changedBy: reservation.customerId,
      }),
    );
    if (confirms) {
      reservation.status = 'Confirmed';
    }
    reservation.version++;

    return HttpResponse.json(toReservationDetails(db, reservation));
  }),

  mock('post', '/api/reservations/:id/cancel', ({ params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return unauthorized();
    }
    if (!reservation) {
      return problem(404, 'Reservations.NotFound');
    }
    if (!customerActions(reservation).includes('Cancel')) {
      return problem(409, 'Reservations.InvalidTransition');
    }

    reservation.history.push(
      historyEntry({
        event: 'Cancelled',
        fromStatus: reservation.status,
        toStatus: 'Cancelled',
        changedAt: new Date(),
        changedBy: reservation.customerId,
      }),
    );
    reservation.status = 'Cancelled';
    reservation.version++;

    return HttpResponse.json(toReservationDetails(mockDb(), reservation));
  }),
];
