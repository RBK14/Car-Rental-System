import type {
  AttentionItem,
  CancelReservationRequest,
  ExtendReservationRequest,
  IssueCarRequest,
  ReplaceCarRequest,
  ReservationAction,
  ReservationConflict,
  ReservationEvent,
  ReservationStatus,
  ReturnCarRequest,
  StaffDashboardResponse,
  StaffReservationCounts,
  StaffSearchResponse,
  UpdateReservationNotesRequest,
  VersionedRequest,
} from '@api/draft/model';
import { HttpResponse } from 'msw';
import {
  toCustomerSummary,
  toFleetCarItem,
  toStaffReservationDetails,
  toStaffReservationListItem,
} from '../db/mappers';
import { MOCK_STAFF_ID, mockDb } from '../db/mock-db';
import { historyEntry, type HistoryRecord, type ReservationRecord } from '../db/records';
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
import {
  balanceOf,
  hasActiveRental,
  hasOverlap,
  isCarFree,
  RENTAL_STATUSES,
  staffActions,
} from '../rules/reservation-rules';
import { fleetSummary } from './fleet-handlers';

const HOUR = 60 * 60 * 1000;

function staffId(): number {
  return requestUser()?.id ?? MOCK_STAFF_ID;
}

function findReservation(id: unknown): ReservationRecord | undefined {
  return mockDb().reservations.find((reservation) => reservation.id === Number(id));
}

function isSameDay(a: Date, b: Date): boolean {
  return a.toDateString() === b.toDateString();
}

type Change = Partial<Omit<HistoryRecord, 'event' | 'changedAt' | 'changedBy'>> & {
  event: ReservationEvent;
  toStatus?: ReservationStatus;
};

/**
 * Runs a staff operation on a reservation: checks the version (optimistic concurrency) and that the operation is
 * allowed now, applies it and records one history row (RB-19). `apply` returns the change, `undefined` when nothing
 * goes to the history (notes) or a problem response.
 */
async function operation<T extends VersionedRequest>(
  id: unknown,
  request: Request,
  action: ReservationAction,
  apply: (reservation: ReservationRecord, body: T, now: Date) => Change | Response | undefined,
  precheck?: (reservation: ReservationRecord, now: Date) => Response | undefined,
) {
  const reservation = findReservation(id);
  if (!reservation) {
    return problem(404, 'Reservations.NotFound');
  }
  const body = (await request.json()) as T;
  const now = new Date();
  if (body.version !== reservation.version) {
    return problem(409, 'Reservations.ConcurrentModification');
  }
  const early = precheck?.(reservation, now);
  if (early) {
    return early;
  }
  if (!staffActions(reservation, now).includes(action)) {
    return problem(409, 'Reservations.InvalidTransition');
  }

  const fromStatus = reservation.status;
  const result = apply(reservation, body, now);
  if (result instanceof Response) {
    return result;
  }
  if (result) {
    const { toStatus, ...details } = result;
    reservation.history.push(
      historyEntry({
        ...details,
        fromStatus: toStatus ? fromStatus : null,
        toStatus: toStatus ?? null,
        changedAt: now,
        changedBy: staffId(),
      }),
    );
    if (toStatus) {
      reservation.status = toStatus;
    }
  }
  reservation.version++;

  return HttpResponse.json(toStaffReservationDetails(mockDb(), reservation, now));
}

function validateHandover(body: IssueCarRequest | ReturnCarRequest) {
  if (!Number.isInteger(body.mileage) || body.mileage < 0) {
    return validationProblem({ mileage: 'Validation.Required' });
  }
  if (!Number.isInteger(body.energyLevel) || body.energyLevel < 0 || body.energyLevel > 100) {
    return validationProblem({ energyLevel: 'Validation.OutOfRange' });
  }
  return undefined;
}

/** Reservations whose car is held by a late return or another rental (RB-27). */
export function reservationConflicts(now: Date): ReservationConflict[] {
  const db = mockDb();
  return db.reservations
    .filter((r) => ['PendingPayment', 'Confirmed'].includes(r.status))
    .flatMap((r) => {
      const blocking = db.reservations.find(
        (other) =>
          other.id !== r.id && other.carId === r.carId && RENTAL_STATUSES.includes(other.status),
      );
      if (!blocking) {
        return [];
      }
      const late = blocking.status === 'LateReturn' || blocking.endAt < now;
      if (!late && blocking.endAt <= r.startAt) {
        return [];
      }
      return [
        {
          reservation: toStaffReservationListItem(db, r),
          reason: late ? ('CarLateReturn' as const) : ('OverlappingRental' as const),
          blockingReservationNumber: blocking.number,
        },
      ];
    });
}

/** Staff side of reservations (CRS-106, CRS-107, CRS-110, CRS-114). */
export const staffReservationsHandlers = [
  mock('get', '/api/staff/dashboard', () => {
    const db = mockDb();
    const now = new Date();
    const item = (reservation: ReservationRecord) => toStaffReservationListItem(db, reservation);

    const attention: AttentionItem[] = [
      ...db.reservations
        .filter((r) => r.status === 'LateReturn' || (r.status === 'CarIssued' && r.endAt < now))
        .map((r) => ({ reason: 'LateReturn' as const, reservation: item(r) })),
      ...reservationConflicts(now).map((c) => ({
        reason: 'Conflict' as const,
        reservation: c.reservation,
      })),
      ...db.reservations
        .filter(
          (r) =>
            r.status === 'PendingPayment' && r.startAt.getTime() - now.getTime() < 2 * 24 * HOUR,
        )
        .map((r) => ({ reason: 'PendingPayment' as const, reservation: item(r) })),
      ...db.reservations
        .filter((r) => r.status === 'Completed' && balanceOf(r) > 0)
        .map((r) => ({ reason: 'OutstandingBalance' as const, reservation: item(r) })),
    ];

    const body: StaffDashboardResponse = {
      pickupsToday: db.reservations
        .filter((r) => r.status === 'Confirmed' && isSameDay(r.startAt, now))
        .map(item),
      returnsToday: db.reservations
        .filter((r) => RENTAL_STATUSES.includes(r.status) && isSameDay(r.endAt, now))
        .map(item),
      activeRentals: db.reservations.filter((r) => RENTAL_STATUSES.includes(r.status)).length,
      fleet: fleetSummary(now),
      attention,
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/staff/search', ({ request }) => {
    const db = mockDb();
    const now = new Date();
    const q = new URL(request.url).searchParams.get('q')?.trim() ?? '';
    if (!q) {
      return validationProblem({ q: 'Validation.Required' });
    }
    const customers = db.users.filter(
      (u) =>
        u.roles.includes('Customer') &&
        includesText([u.firstName, u.lastName, u.email, u.phoneNumber], q),
    );
    const body: StaffSearchResponse = {
      reservations: db.reservations
        .filter((r) => includesText([r.number], q))
        .slice(0, 5)
        .map((r) => toStaffReservationListItem(db, r)),
      customers: customers.slice(0, 5).map(toCustomerSummary),
      cars: db.cars
        .map((car) => toFleetCarItem(db, car, now))
        .filter((car) => includesText([car.registrationNumber, car.make, car.model], q))
        .slice(0, 5),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/staff/conflicts', () => HttpResponse.json(reservationConflicts(new Date()))),

  mock('get', '/api/staff/reservations/counts', () => {
    const db = mockDb();
    const now = new Date();
    const count = (status: ReservationStatus) =>
      db.reservations.filter((r) => r.status === status).length;
    const body: StaffReservationCounts = {
      all: db.reservations.length,
      pendingPayment: count('PendingPayment'),
      confirmed: count('Confirmed'),
      carIssued: count('CarIssued'),
      lateReturn: count('LateReturn'),
      completed: count('Completed'),
      cancelled: count('Cancelled'),
      noShow: count('NoShow'),
      issuesToday: db.reservations.filter(
        (r) => r.status === 'Confirmed' && isSameDay(r.startAt, now),
      ).length,
      returnsToday: db.reservations.filter(
        (r) => RENTAL_STATUSES.includes(r.status) && isSameDay(r.endAt, now),
      ).length,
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

    const items = db.reservations
      .filter((r) => statuses.length === 0 || statuses.includes(r.status))
      .filter((r) => !from || r.endAt > from)
      .filter((r) => !to || r.startAt < to)
      .filter((r) => {
        const customer = db.users.find((u) => u.id === r.customerId)!;
        return includesText(
          [r.number, customer.firstName, customer.lastName, customer.email],
          search,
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

  mock('patch', '/api/staff/reservations/:id/notes', ({ request, params }) =>
    operation<UpdateReservationNotesRequest>(params['id'], request, 'EditNotes', (r, body) => {
      r.notes = body.notes ?? null;
      return undefined;
    }),
  ),

  mock('post', '/api/staff/reservations/:id/cancel', ({ request, params }) =>
    operation<CancelReservationRequest>(params['id'], request, 'Cancel', (_r, body) => ({
      event: 'Cancelled',
      toStatus: 'Cancelled',
      note: body.reason ?? null,
    })),
  ),

  mock('post', '/api/staff/reservations/:id/issue', ({ request, params }) =>
    operation<IssueCarRequest>(params['id'], request, 'Issue', (r, body, now) => {
      const invalid = validateHandover(body);
      if (invalid) {
        return invalid;
      }
      // RB-26: the car is still out on another rental.
      if (hasActiveRental(r.carId, mockDb().reservations, r.id)) {
        return problem(409, 'Reservations.CarStillRented');
      }
      const car = mockDb().cars.find((c) => c.id === r.carId)!;
      car.mileage = Math.max(car.mileage, body.mileage);
      r.handovers.push({
        kind: 'Issue',
        occurredAt: now,
        mileage: body.mileage,
        energyLevel: body.energyLevel,
        note: body.note ?? null,
        performedBy: staffId(),
      });
      return { event: 'Issued', toStatus: 'CarIssued' };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/return', ({ request, params }) =>
    operation<ReturnCarRequest>(params['id'], request, 'Return', (r, body, now) => {
      const invalid = validateHandover(body);
      if (invalid) {
        return invalid;
      }
      const issue = r.handovers.find((h) => h.kind === 'Issue');
      if (issue && body.mileage < issue.mileage) {
        return validationProblem({ mileage: 'Reservations.MileageBelowIssue' });
      }
      const db = mockDb();
      const car = db.cars.find((c) => c.id === r.carId)!;
      car.mileage = body.mileage;
      if (body.needsService && car.status === 'Available') {
        db.carStatusHistory.push({
          carId: car.id,
          fromStatus: car.status,
          toStatus: 'Unavailable',
          reason: 'serwis',
          changedBy: staffId(),
          changedAt: now,
        });
        car.status = 'Unavailable';
        car.unavailableReason = 'serwis';
        car.version++;
      }
      r.handovers.push({
        kind: 'Return',
        occurredAt: now,
        mileage: body.mileage,
        energyLevel: body.energyLevel,
        note: body.note ?? null,
        performedBy: staffId(),
      });
      // Completed whatever the balance (RB-30).
      return { event: 'Returned', toStatus: 'Completed' };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/mark-late', ({ request, params }) =>
    operation<VersionedRequest>(
      params['id'],
      request,
      'MarkLate',
      () => ({ event: 'MarkedLate', toStatus: 'LateReturn' }),
      (r, now) =>
        r.status === 'CarIssued' && r.endAt >= now
          ? problem(409, 'Reservations.NotOverdue')
          : undefined,
    ),
  ),

  mock('post', '/api/staff/reservations/:id/mark-no-show', ({ request, params }) =>
    operation<VersionedRequest>(
      params['id'],
      request,
      'MarkNoShow',
      () => ({ event: 'MarkedNoShow', toStatus: 'NoShow' }),
      // RB-16: at the earliest an hour after the planned start.
      (r, now) =>
        r.status === 'Confirmed' && now.getTime() < r.startAt.getTime() + HOUR
          ? problem(409, 'Reservations.NoShowTooEarly')
          : undefined,
    ),
  ),

  mock('get', '/api/staff/reservations/:id/replacement-cars', ({ params }) => {
    const db = mockDb();
    const r = findReservation(params['id']);
    if (!r) {
      return problem(404, 'Reservations.NotFound');
    }
    const now = new Date();
    const current = db.cars.find((c) => c.id === r.carId)!;
    return HttpResponse.json(
      db.cars
        .filter(
          (car) =>
            car.id !== current.id &&
            car.categoryId === current.categoryId &&
            car.transmission === current.transmission &&
            isCarFree(car, db.reservations, r.startAt, r.endAt, now, r.id),
        )
        .map((car) => toFleetCarItem(db, car, now)),
    );
  }),

  mock('post', '/api/staff/reservations/:id/replace-car', ({ request, params }) =>
    operation<ReplaceCarRequest>(params['id'], request, 'ReplaceCar', (r, body, now) => {
      const db = mockDb();
      const current = db.cars.find((c) => c.id === r.carId)!;
      const replacement = db.cars.find((c) => c.id === body.carId);
      // RB-28: same category and transmission; the price does not change (RB-17).
      if (
        !replacement ||
        replacement.id === current.id ||
        replacement.categoryId !== current.categoryId ||
        replacement.transmission !== current.transmission ||
        replacement.status !== 'Available'
      ) {
        return problem(409, 'Reservations.InvalidReplacementCar');
      }
      if (hasOverlap(replacement.id, db.reservations, r.startAt, r.endAt, now, r.id)) {
        return problem(409, 'Reservations.Overlap');
      }
      const oldCarId = r.carId;
      r.carId = replacement.id;
      return { event: 'CarReplaced', oldCarId, newCarId: replacement.id };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/extend', ({ request, params }) =>
    operation<ExtendReservationRequest>(params['id'], request, 'Extend', (r, body, now) => {
      const endAt = parseDate(body.endAt);
      if (!endAt) {
        return validationProblem({ endAt: 'Validation.Required' });
      }
      if (endAt <= r.endAt) {
        return problem(409, 'Reservations.TermShorteningNotAllowed');
      }
      const penalty = body.penaltyAmount ?? null;
      if (penalty !== null && (penalty < 0 || !body.penaltyReason?.trim())) {
        return validationProblem({ penaltyReason: 'Reservations.PenaltyReasonRequired' });
      }
      if (hasOverlap(r.carId, mockDb().reservations, r.endAt, endAt, now, r.id)) {
        return problem(409, 'Reservations.Overlap');
      }
      const oldEndAt = r.endAt;
      r.endAt = endAt;
      if (penalty) {
        r.penaltyAmount += penalty;
        r.penaltyReason = body.penaltyReason!.trim();
      }
      // RB-31: the extension restores "car issued".
      return {
        event: 'TermExtended',
        toStatus: 'CarIssued',
        oldEndAt,
        newEndAt: endAt,
        penaltyAmount: penalty,
        penaltyReason: penalty ? r.penaltyReason : null,
      };
    }),
  ),
];
