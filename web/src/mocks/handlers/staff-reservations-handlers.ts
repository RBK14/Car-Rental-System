import type {
  CancelReservationRequest,
  HandoverRequest,
  ReservationAction,
  ReservationEvent,
  ReservationStatus,
  StaffDashboardResponse,
  UpdateReservationNotesRequest,
  VersionedRequest,
} from '@api/draft/model';
import { HttpResponse } from 'msw';
import { toStaffReservationDetails, toStaffReservationListItem } from '../db/mappers';
import { MOCK_STAFF_ID, mockDb } from '../db/mock-db';
import type { ReservationRecord } from '../db/records';
import {
  includesText,
  mock,
  paginate,
  parseDate,
  problem,
  sortBy,
  validationProblem,
} from '../http/mock-http';
import { requestUser } from '../http/session';
import { staffActions } from '../rules/reservation-rules';
import { fleetStatusSummary } from './fleet-handlers';

function staffId(): number {
  return requestUser()?.id ?? MOCK_STAFF_ID;
}

function findReservation(id: unknown): ReservationRecord | undefined {
  return mockDb().reservations.find((reservation) => reservation.id === Number(id));
}

function isSameDay(a: Date, b: Date): boolean {
  return a.toDateString() === b.toDateString();
}

/**
 * Runs a staff action on a reservation: checks that it exists, that the action is allowed in its status and that
 * the version matches (optimistic concurrency), then applies the change and records it in the history (RB-19).
 */
async function transition(
  id: unknown,
  request: Request,
  action: ReservationAction,
  apply: (
    reservation: ReservationRecord,
    body: VersionedRequest & Record<string, unknown>,
  ) =>
    | { event: ReservationEvent; toStatus: ReservationStatus; note?: string | null }
    | Response
    | void,
) {
  const reservation = findReservation(id);
  if (!reservation) {
    return problem(404, 'Reservations.NotFound');
  }
  const body = (await request.json()) as VersionedRequest & Record<string, unknown>;
  const now = new Date();
  if (body.version !== reservation.version) {
    return problem(409, 'Reservations.ConcurrentModification');
  }
  if (!staffActions(reservation, now).includes(action)) {
    return problem(409, 'Reservations.ActionNotAllowed');
  }

  const fromStatus = reservation.status;
  const result = apply(reservation, body);
  if (result instanceof Response) {
    return result;
  }
  if (result) {
    reservation.status = result.toStatus;
    reservation.history.push({
      event: result.event,
      fromStatus,
      toStatus: result.toStatus,
      changedAt: now,
      changedBy: staffId(),
      note: result.note ?? null,
    });
  }
  reservation.version++;

  return HttpResponse.json(toStaffReservationDetails(mockDb(), reservation, now));
}

/** Handover protocol of issue or return (RB-09, RB-10); mileage cannot go down. */
function handover(kind: 'Issue' | 'Return') {
  return (reservation: ReservationRecord, body: VersionedRequest & Record<string, unknown>) => {
    const { mileage, energyLevel, note } = body as unknown as HandoverRequest;
    const car = mockDb().cars.find((item) => item.id === reservation.carId)!;

    if (!Number.isInteger(mileage) || mileage < 0) {
      return validationProblem({ mileage: 'Validation.Required' });
    }
    if (!Number.isInteger(energyLevel) || energyLevel < 0 || energyLevel > 100) {
      return validationProblem({ energyLevel: 'Validation.OutOfRange' });
    }
    if (mileage < car.mileage) {
      return problem(409, 'Reservations.MileageDecreased');
    }

    car.mileage = mileage;
    reservation.handovers.push({
      kind,
      occurredAt: new Date(),
      mileage,
      energyLevel,
      note: note ?? null,
      performedBy: staffId(),
    });

    return kind === 'Issue'
      ? { event: 'Issued' as const, toStatus: 'CarIssued' as const }
      : { event: 'Returned' as const, toStatus: 'Completed' as const };
  };
}

export const staffReservationsHandlers = [
  mock('get', '/api/staff/dashboard', () => {
    const db = mockDb();
    const now = new Date();
    const item = (reservation: ReservationRecord) => toStaffReservationListItem(db, reservation);

    const body: StaffDashboardResponse = {
      pickupsToday: db.reservations
        .filter((r) => r.status === 'Confirmed' && isSameDay(r.startAt, now))
        .map(item),
      returnsToday: db.reservations
        .filter((r) => ['CarIssued', 'LateReturn'].includes(r.status) && isSameDay(r.endAt, now))
        .map(item),
      activeRentals: db.reservations.filter((r) => ['CarIssued', 'LateReturn'].includes(r.status))
        .length,
      fleet: fleetStatusSummary(now),
      attention: db.reservations
        .filter(
          (r) =>
            r.status === 'LateReturn' ||
            (r.status === 'CarIssued' && r.endAt < now) ||
            (r.status === 'Confirmed' && r.startAt < now && !isSameDay(r.startAt, now)),
        )
        .map(item),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/staff/reservations', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const statuses = url.searchParams.getAll('status');
    const search = url.searchParams.get('search');
    const from = parseDate(url.searchParams.get('from'));
    const to = parseDate(url.searchParams.get('to'));
    const categoryId = Number(url.searchParams.get('categoryId')) || null;

    const items = db.reservations
      .filter((r) => statuses.length === 0 || statuses.includes(r.status))
      .filter((r) => !from || r.endAt >= from)
      .filter((r) => !to || r.startAt < to)
      .filter((r) => {
        const car = db.cars.find((c) => c.id === r.carId)!;
        const customer = db.users.find((u) => u.id === r.customerId)!;
        return (
          (!categoryId || car.categoryId === categoryId) &&
          includesText(
            [
              r.number,
              customer.firstName,
              customer.lastName,
              customer.email,
              car.registrationNumber,
            ],
            search,
          )
        );
      });

    const sorted = sortBy(
      items,
      url.searchParams.get('sort'),
      {
        startAt: (r) => r.startAt,
        endAt: (r) => r.endAt,
        number: (r) => r.number,
        createdAt: (r) => r.createdAt,
      },
      '-startAt',
    );
    return HttpResponse.json(
      paginate(
        sorted.map((r) => toStaffReservationListItem(db, r)),
        url,
      ),
    );
  }),

  mock('get', '/api/staff/reservations/:id', ({ params }) => {
    const reservation = findReservation(params['id']);
    return reservation
      ? HttpResponse.json(toStaffReservationDetails(mockDb(), reservation, new Date()))
      : problem(404, 'Reservations.NotFound');
  }),

  mock('put', '/api/staff/reservations/:id/notes', ({ request, params }) =>
    transition(params['id'], request, 'EditNotes', (reservation, body) => {
      reservation.notes = (body as unknown as UpdateReservationNotesRequest).notes ?? null;
    }),
  ),

  mock('post', '/api/staff/reservations/:id/issue', ({ request, params }) =>
    transition(params['id'], request, 'Issue', handover('Issue')),
  ),

  mock('post', '/api/staff/reservations/:id/return', ({ request, params }) =>
    transition(params['id'], request, 'Return', handover('Return')),
  ),

  mock('post', '/api/staff/reservations/:id/cancel', ({ request, params }) =>
    transition(params['id'], request, 'Cancel', (_reservation, body) => ({
      event: 'Cancelled',
      toStatus: 'Cancelled',
      note: (body as unknown as CancelReservationRequest).reason ?? null,
    })),
  ),

  mock('post', '/api/staff/reservations/:id/no-show', ({ request, params }) =>
    transition(params['id'], request, 'MarkNoShow', () => ({
      event: 'MarkedNoShow',
      toStatus: 'NoShow',
    })),
  ),

  mock('post', '/api/staff/reservations/:id/late-return', ({ request, params }) =>
    transition(params['id'], request, 'MarkLateReturn', () => ({
      event: 'MarkedLate',
      toStatus: 'LateReturn',
    })),
  ),
];
