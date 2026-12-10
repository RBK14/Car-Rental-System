import type {
  ExtendReservationTermRequest,
  HandoverProtocolRequest,
  ReplaceCarRequest,
  ReservationConflictItem,
  ReservationEvent,
  ReservationStatus,
  ReturnCarRequest,
  StaffDashboardResponse,
  StaffDashboardSection,
  StaffReservationCounts,
  UpdateReservationNotesRequest,
} from '@api/generated/model';
import { HttpResponse } from 'msw';
import {
  toConflictItem,
  toReplacementCarItem,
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
  BEFORE_ISSUE_STATUSES,
  blockingRentalOf,
  blocksCar,
  endOfToday,
  hasOverlap,
  hasRentalInProgress,
  IN_RENTAL_STATUSES,
  isCarFree,
  isNoShowTooEarly,
  priceOf,
  startOfToday,
} from '../rules/reservation-rules';
import { fleetSummary } from './fleet-handlers';

function staffId(): number {
  return requestUser()?.id ?? MOCK_STAFF_ID;
}

function findReservation(id: unknown): ReservationRecord | undefined {
  return mockDb().reservations.find((reservation) => reservation.id === Number(id));
}

function isToday(date: Date, now: Date): boolean {
  return date >= startOfToday(now) && date < endOfToday(now);
}

type Change = Partial<Omit<HistoryRecord, 'id' | 'event' | 'changedAt' | 'changedBy'>> & {
  event: ReservationEvent;
  toStatus?: ReservationStatus;
};

/**
 * Runs a staff operation on a reservation, applies it and records one history row (RB-19). `apply` returns the
 * change, `undefined` when nothing goes to the history (notes), or a problem response.
 */
async function operation<T>(
  id: unknown,
  request: Request,
  apply: (reservation: ReservationRecord, body: T, now: Date) => Change | Response | undefined,
) {
  const reservation = findReservation(id);
  if (!reservation) {
    return problem(404, 'Reservations.NotFound');
  }
  const text = await request.text();
  const body = (text ? JSON.parse(text) : {}) as T;
  const now = new Date();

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

  return HttpResponse.json(toStaffReservationDetails(mockDb(), reservation));
}

function validateHandover(body: Partial<HandoverProtocolRequest>) {
  const errors: Record<string, string> = {};
  if (body.mileage === undefined || body.mileage === null) {
    errors['mileage'] = 'Reservations.MileageRequired';
  } else if (!Number.isInteger(body.mileage) || body.mileage < 0) {
    errors['mileage'] = 'Reservations.InvalidMileage';
  }
  if (body.energyLevel === undefined || body.energyLevel === null) {
    errors['energyLevel'] = 'Reservations.EnergyLevelRequired';
  } else if (body.energyLevel < 0 || body.energyLevel > 100) {
    errors['energyLevel'] = 'Reservations.InvalidEnergyLevel';
  }
  return Object.keys(errors).length > 0 ? validationProblem(errors) : undefined;
}

/**
 * Pending and confirmed reservations that cannot get their car (RB-27, CRS-122): a blocking rental of the car, or the
 * car made unavailable or retired. A reservation matching several kinds appears once, as a blocking rental.
 */
export function reservationConflicts(now: Date): ReservationConflictItem[] {
  const db = mockDb();
  return db.reservations
    .filter((r) => BEFORE_ISSUE_STATUSES.includes(r.status))
    .flatMap((r) => {
      const blocking = blockingRentalOf(r.carId, db.reservations, now, r.id);
      const car = db.cars.find((c) => c.id === r.carId)!;
      return blocking || car.status !== 'Available' ? [toConflictItem(db, r, blocking)] : [];
    })
    .sort((a, b) => a.startAt.localeCompare(b.startAt));
}

function limitOf(url: URL): number | Response {
  const limit = Number(url.searchParams.get('limit') ?? 10);
  return Number.isInteger(limit) && limit >= 1 && limit <= 50
    ? limit
    : validationProblem({ limit: 'Reservations.InvalidLimit' });
}

/** Reservations matching the search and the term of the list (also used by its counters). */
function filteredReservations(url: URL): ReservationRecord[] | Response {
  const db = mockDb();
  const search = url.searchParams.get('search');
  const from = parseDate(url.searchParams.get('from'));
  const to = parseDate(url.searchParams.get('to'));
  if (from && to && to <= from) {
    return validationProblem({ to: 'Reservations.InvalidDateRange' });
  }
  return db.reservations
    .filter((r) => !from || r.endAt > from)
    .filter((r) => !to || r.startAt < to)
    .filter((r) => {
      const customer = db.users.find((u) => u.id === r.customerId)!;
      return includesText(
        [r.number, customer.firstName, customer.lastName, customer.email],
        search,
      );
    });
}

/** Staff side of reservations, as in the backend (CRS-106, CRS-107, CRS-110, CRS-122). */
export const staffReservationsHandlers = [
  mock('get', '/api/staff/dashboard', ({ request }) => {
    const limit = limitOf(new URL(request.url));
    if (limit instanceof Response) {
      return limit;
    }
    const db = mockDb();
    const now = new Date();
    const section = (
      items: ReservationRecord[],
      order: (r: ReservationRecord) => number,
    ): StaffDashboardSection => ({
      count: items.length,
      items: [...items]
        .sort((a, b) => order(a) - order(b))
        .slice(0, limit)
        .map((r) => toStaffReservationListItem(db, r)),
    });
    const conflicts = reservationConflicts(now);

    const body: StaffDashboardResponse = {
      pickups: section(
        db.reservations.filter(
          (r) => BEFORE_ISSUE_STATUSES.includes(r.status) && isToday(r.startAt, now),
        ),
        (r) => r.startAt.getTime(),
      ),
      returns: section(
        db.reservations.filter(
          (r) => IN_RENTAL_STATUSES.includes(r.status) && isToday(r.endAt, now),
        ),
        (r) => r.endAt.getTime(),
      ),
      activeRentals: section(
        db.reservations.filter((r) => IN_RENTAL_STATUSES.includes(r.status)),
        (r) => r.endAt.getTime(),
      ),
      fleet: fleetSummary(now),
      attention: {
        lateReturns: section(
          db.reservations.filter((r) => blocksCar(r, now)),
          (r) => r.endAt.getTime(),
        ),
        conflicts: { count: conflicts.length, items: conflicts.slice(0, limit) },
        pendingPayments: section(
          db.reservations.filter((r) => r.status === 'PendingPayment'),
          (r) => r.startAt.getTime(),
        ),
        outstandingBalances: section(
          db.reservations.filter(
            (r) =>
              (IN_RENTAL_STATUSES.includes(r.status) || r.status === 'Completed') &&
              balanceOf(r) > 0,
          ),
          (r) => -balanceOf(r),
        ),
      },
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/staff/conflicts', () => HttpResponse.json(reservationConflicts(new Date()))),

  mock('get', '/api/staff/reservations/counts', ({ request }) => {
    const reservations = filteredReservations(new URL(request.url));
    if (reservations instanceof Response) {
      return reservations;
    }
    const count = (status: ReservationStatus) =>
      reservations.filter((r) => r.status === status).length;
    const body: StaffReservationCounts = {
      all: reservations.length,
      pendingPayment: count('PendingPayment'),
      confirmed: count('Confirmed'),
      carIssued: count('CarIssued'),
      lateReturn: count('LateReturn'),
      completed: count('Completed'),
      cancelled: count('Cancelled'),
      noShow: count('NoShow'),
      toIssue: count('Confirmed'),
      toReturn: count('CarIssued') + count('LateReturn'),
    };
    return HttpResponse.json(body);
  }),

  mock('get', '/api/staff/reservations', ({ request }) => {
    const db = mockDb();
    const url = new URL(request.url);
    const reservations = filteredReservations(url);
    if (reservations instanceof Response) {
      return reservations;
    }
    const status = url.searchParams.get('status');

    const sorted = sortBy(
      reservations.filter((r) => !status || r.status === status),
      url.searchParams.get('sort'),
      {
        startAt: (r) => r.startAt,
        endAt: (r) => r.endAt,
        createdAt: (r) => r.createdAt,
        number: (r) => r.number,
        totalPrice: (r) => priceOf(r).totalPrice,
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
      ? HttpResponse.json(toStaffReservationDetails(mockDb(), reservation))
      : problem(404, 'Reservations.NotFound');
  }),

  mock('patch', '/api/staff/reservations/:id/notes', ({ request, params }) =>
    operation<UpdateReservationNotesRequest>(params['id'], request, (r, body) => {
      if ((body.notes?.length ?? 0) > 1000) {
        return validationProblem({ notes: 'Reservations.NotesTooLong' });
      }
      r.notes = body.notes?.trim() || null;
      return undefined;
    }),
  ),

  mock('post', '/api/staff/reservations/:id/cancel', ({ request, params }) =>
    operation<unknown>(params['id'], request, (r) =>
      BEFORE_ISSUE_STATUSES.includes(r.status)
        ? { event: 'Cancelled', toStatus: 'Cancelled' }
        : problem(409, 'Reservations.CannotCancel'),
    ),
  ),

  mock('post', '/api/staff/reservations/:id/issue', ({ request, params }) =>
    operation<HandoverProtocolRequest>(params['id'], request, (r, body, now) => {
      const invalid = validateHandover(body);
      if (invalid) {
        return invalid;
      }
      if (r.status !== 'Confirmed') {
        return problem(409, 'Reservations.CannotIssue');
      }
      // RB-26: the car is still out on another rental.
      if (hasRentalInProgress(r.carId, mockDb().reservations, r.id)) {
        return problem(409, 'Reservations.CarStillRented');
      }
      // RT-05: the issue mileage cannot go below the car's recorded mileage.
      if (body.mileage! < mockDb().cars.find((c) => c.id === r.carId)!.mileage) {
        return problem(409, 'Reservations.InvalidIssueMileage');
      }
      r.handovers.push({
        id: mockDb().nextId(),
        kind: 'Issue',
        occurredAt: now,
        mileage: body.mileage!,
        energyLevel: body.energyLevel!,
        note: body.note?.trim() || null,
        performedBy: staffId(),
      });
      return { event: 'Issued', toStatus: 'CarIssued' };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/return', ({ request, params }) =>
    operation<ReturnCarRequest>(params['id'], request, (r, body, now) => {
      const invalid = validateHandover(body);
      if (invalid) {
        return invalid;
      }
      if (!IN_RENTAL_STATUSES.includes(r.status)) {
        return problem(409, 'Reservations.CannotReturn');
      }
      const issue = r.handovers.find((h) => h.kind === 'Issue');
      if (issue && body.mileage! < issue.mileage) {
        return problem(409, 'Reservations.InvalidReturnMileage');
      }
      const db = mockDb();
      const car = db.cars.find((c) => c.id === r.carId)!;
      // The mileage never goes back (ICarUsage).
      car.mileage = Math.max(car.mileage, body.mileage!);
      if (body.requiresService && car.status === 'Available') {
        car.status = 'Unavailable';
        car.unavailableReason = 'Service';
      }
      r.handovers.push({
        id: db.nextId(),
        kind: 'Return',
        occurredAt: now,
        mileage: body.mileage!,
        energyLevel: body.energyLevel!,
        note: body.note?.trim() || null,
        performedBy: staffId(),
      });
      // Completed whatever the balance (RB-30).
      return { event: 'Returned', toStatus: 'Completed' };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/mark-late', ({ request, params }) =>
    operation<unknown>(params['id'], request, (r, _body, now) => {
      if (r.status !== 'CarIssued') {
        return problem(409, 'Reservations.CannotMarkLate');
      }
      return r.endAt > now
        ? problem(409, 'Reservations.ReturnNotYetDue')
        : { event: 'MarkedLate', toStatus: 'LateReturn' };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/mark-no-show', ({ request, params }) =>
    operation<unknown>(params['id'], request, (r, _body, now) => {
      if (r.status !== 'Confirmed') {
        return problem(409, 'Reservations.CannotMarkNoShow');
      }
      // RB-16: at the earliest an hour after the planned start.
      return isNoShowTooEarly(r, now)
        ? problem(409, 'Reservations.NoShowTooEarly')
        : { event: 'MarkedNoShow', toStatus: 'NoShow' };
    }),
  ),

  mock('get', '/api/staff/reservations/:id/replacement-cars', ({ params }) => {
    const db = mockDb();
    const r = findReservation(params['id']);
    if (!r) {
      return problem(404, 'Reservations.NotFound');
    }
    if (!BEFORE_ISSUE_STATUSES.includes(r.status)) {
      return problem(409, 'Reservations.CannotReplaceCar');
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
        .map((car) => toReplacementCarItem(db, car)),
    );
  }),

  mock('post', '/api/staff/reservations/:id/replace-car', ({ request, params }) =>
    operation<ReplaceCarRequest>(params['id'], request, (r, body, now) => {
      const db = mockDb();
      if (!BEFORE_ISSUE_STATUSES.includes(r.status)) {
        return problem(409, 'Reservations.CannotReplaceCar');
      }
      const current = db.cars.find((c) => c.id === r.carId)!;
      const replacement = db.cars.find((c) => c.id === body.carId);
      if (!replacement) {
        return problem(404, 'Reservations.CarNotFound');
      }
      // RB-28: same category and transmission; the price does not change (RB-17).
      if (
        replacement.id === current.id ||
        replacement.categoryId !== current.categoryId ||
        replacement.transmission !== current.transmission
      ) {
        return problem(409, 'Reservations.InvalidReplacementCar');
      }
      if (replacement.status !== 'Available') {
        return problem(409, 'Reservations.CarUnavailable');
      }
      if (blockingRentalOf(replacement.id, db.reservations, now)) {
        return problem(409, 'Reservations.CarStillRented');
      }
      if (hasOverlap(replacement.id, db.reservations, r.startAt, r.endAt, r.id)) {
        return problem(409, 'Reservations.Overlap');
      }
      const oldCarId = r.carId;
      r.carId = replacement.id;
      return { event: 'CarReplaced', oldCarId, newCarId: replacement.id };
    }),
  ),

  mock('post', '/api/staff/reservations/:id/extend', ({ request, params }) =>
    operation<ExtendReservationTermRequest>(params['id'], request, (r, body, now) => {
      const endAt = parseDate(body.endAt ?? null);
      const penalty = body.penaltyAmount ?? null;
      const reason = body.penaltyReason?.trim() || null;
      const errors: Record<string, string> = {};
      if (!endAt) {
        errors['endAt'] = 'Reservations.EndAtRequired';
      }
      if (penalty !== null && penalty <= 0) {
        errors['penaltyAmount'] = 'Reservations.InvalidPenaltyAmount';
      }
      if (penalty !== null && !reason) {
        errors['penaltyReason'] = 'Reservations.PenaltyReasonRequired';
      }
      if (penalty === null && reason) {
        errors['penaltyAmount'] = 'Reservations.PenaltyAmountRequired';
      }
      if (Object.keys(errors).length > 0) {
        return validationProblem(errors);
      }
      if (r.status !== 'LateReturn') {
        return problem(409, 'Reservations.CannotExtendTerm');
      }
      if (endAt! <= r.endAt) {
        return problem(409, 'Reservations.TermShorteningNotAllowed');
      }
      if (endAt! <= now) {
        return problem(409, 'Reservations.ExtendedEndInPast');
      }
      if (hasOverlap(r.carId, mockDb().reservations, r.endAt, endAt!, r.id)) {
        return problem(409, 'Reservations.Overlap');
      }
      const oldEndAt = r.endAt;
      r.endAt = endAt!;
      if (penalty !== null) {
        // Penalties add up; the reason is the latest one (CRS-107).
        r.penaltyAmount += penalty;
        r.penaltyReason = reason;
      }
      // RB-31: the extension restores "car issued".
      return {
        event: 'TermExtended',
        toStatus: 'CarIssued',
        oldEndAt,
        newEndAt: endAt,
        penaltyAmount: penalty,
        penaltyReason: penalty !== null ? reason : null,
      };
    }),
  ),
];
