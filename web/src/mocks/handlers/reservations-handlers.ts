import type { CreateReservationRequest, ReservationGroupCounts } from '@api/generated/model';
import { HttpResponse } from 'msw';
import { toReservationDetailsResponse, toReservationResponse } from '../db/mappers';
import { mockDb } from '../db/mock-db';
import { historyEntry, type ReservationRecord } from '../db/records';
import { mock, paginate, parseDate, problem, sortBy, validationProblem } from '../http/mock-http';
import { requestUser } from '../http/session';
import {
  balanceOf,
  BEFORE_ISSUE_STATUSES,
  blockingRentalOf,
  GROUP_STATUSES,
  hasOverlap,
} from '../rules/reservation-rules';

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

/** Customer side of reservations, as in the backend (CRS-11, CRS-105). */
export const reservationsHandlers = [
  mock('post', '/api/reservations', async ({ request }) => {
    const user = requestUser();
    if (!user) {
      return unauthorized();
    }
    const db = mockDb();
    const body = (await request.json()) as Partial<CreateReservationRequest>;
    const now = new Date();

    const startAt = parseDate(body.startAt ?? null);
    const endAt = parseDate(body.endAt ?? null);
    const errors: Record<string, string> = {};
    if (!body.carId) {
      errors['carId'] = 'Reservations.CarIdRequired';
    }
    if (!startAt) {
      errors['startAt'] = 'Reservations.StartAtRequired';
    } else if (startAt < now) {
      errors['startAt'] = 'Reservations.StartInPast';
    }
    if (!endAt) {
      errors['endAt'] = 'Reservations.EndAtRequired';
    } else if (startAt && endAt <= startAt) {
      errors['endAt'] = 'Reservations.InvalidEndAt';
    }
    if (body.acceptTerms !== true) {
      errors['acceptTerms'] = 'Reservations.TermsNotAccepted';
    }
    if (Object.keys(errors).length > 0) {
      return validationProblem(errors);
    }

    const car = db.cars.find((item) => item.id === body.carId);
    if (!car) {
      return problem(404, 'Reservations.CarNotFound');
    }
    if (car.status !== 'Available') {
      return problem(409, 'Reservations.CarUnavailable');
    }
    if (blockingRentalOf(car.id, db.reservations, now)) {
      return problem(409, 'Reservations.CarStillRented');
    }
    // Checked again when creating, so a period taken in the meantime is rejected (RB-04).
    if (hasOverlap(car.id, db.reservations, startAt!, endAt!)) {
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
    };
    db.reservations.push(reservation);

    return HttpResponse.json(toReservationResponse(db, reservation), { status: 201 });
  }),

  mock('get', '/api/reservations/mine', ({ request }) => {
    const user = requestUser();
    if (!user) {
      return unauthorized();
    }
    const db = mockDb();
    const url = new URL(request.url);
    const status = url.searchParams.get('status');
    const group = url.searchParams.get('group')?.toLowerCase();
    if (group && !(group in GROUP_STATUSES)) {
      return validationProblem({ group: 'Reservations.InvalidGroup' });
    }
    const groupStatuses: readonly string[] | null = group
      ? GROUP_STATUSES[group as keyof typeof GROUP_STATUSES]
      : null;

    const items = db.reservations
      .filter((reservation) => reservation.customerId === user.id)
      .filter((reservation) => !status || reservation.status === status)
      .filter((reservation) => !groupStatuses || groupStatuses.includes(reservation.status));

    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      {
        startAt: (r) => r.startAt,
        endAt: (r) => r.endAt,
        createdAt: (r) => r.createdAt,
        number: (r) => r.number,
      },
      '-startAt',
    );
    return HttpResponse.json(
      paginate(
        sorted.map((reservation) => toReservationResponse(db, reservation)),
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
      ? HttpResponse.json(toReservationDetailsResponse(mockDb(), reservation))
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
    if (['Cancelled', 'NoShow'].includes(reservation.status)) {
      return problem(409, 'Reservations.CannotPay');
    }
    const balance = balanceOf(reservation);
    // Balance 0: nothing to pay, the same response again (RB-20, WN-10).
    if (balance <= 0) {
      return HttpResponse.json(toReservationResponse(db, reservation));
    }

    const now = new Date();
    reservation.payments.push({ id: db.nextId(), amount: balance, paidAt: now });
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

    return HttpResponse.json(toReservationResponse(db, reservation));
  }),

  mock('post', '/api/reservations/:id/cancel', ({ params }) => {
    const reservation = ownReservation(params['id']);
    if (reservation === 'unauthorized') {
      return unauthorized();
    }
    if (!reservation) {
      return problem(404, 'Reservations.NotFound');
    }
    if (!BEFORE_ISSUE_STATUSES.includes(reservation.status)) {
      return problem(409, 'Reservations.CannotCancel');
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

    return HttpResponse.json(toReservationResponse(mockDb(), reservation));
  }),
];

/** What CRS-112 adds next to the customer's reservations: the numbers for the tabs. */
export const reservationExtrasHandlers = [
  mock('get', '/api/reservations/mine/counts', () => {
    const user = requestUser();
    if (!user) {
      return unauthorized();
    }
    const own = mockDb().reservations.filter((reservation) => reservation.customerId === user.id);
    const count = (group: keyof typeof GROUP_STATUSES) =>
      own.filter((reservation) =>
        (GROUP_STATUSES[group] as readonly string[]).includes(reservation.status),
      ).length;
    const body: ReservationGroupCounts = {
      active: count('active'),
      history: count('history'),
      cancelled: count('cancelled'),
    };
    return HttpResponse.json(body);
  }),
];
