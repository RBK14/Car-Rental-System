import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { CatalogService as CatalogExtrasService } from '@api/draft/catalog/catalog.service';
import { CatalogService } from '@api/generated/catalog/catalog.service';
import { CategoriesService } from '@api/generated/categories/categories.service';
import { ReservationsService } from '@api/generated/reservations/reservations.service';
import { firstValueFrom, type Observable } from 'rxjs';
import { mockDb } from './db/mock-db';

const DAY = 24 * 60 * 60 * 1000;

/**
 * One reading of the clock for the whole file: two calls a millisecond apart would make a period like
 * `inDays(4)`–`inDays(5)` last 24 h and 1 ms, which is a second started day (RB-06).
 */
const NOW = Date.now();

function inDays(days: number): string {
  return new Date(NOW + days * DAY).toISOString();
}

function call<T>(request: Observable<T>): Promise<T> {
  return firstValueFrom(request);
}

async function errorOf(request: Observable<unknown>): Promise<{ status: number; code: string }> {
  try {
    await firstValueFrom(request);
    return { status: 200, code: '' };
  } catch (error) {
    const response = error as HttpErrorResponse;
    const body = response.error as { code: string; codes?: Record<string, string[]> };
    return {
      status: response.status,
      code: body.codes ? Object.values(body.codes)[0]![0]! : body.code,
    };
  }
}

function carId(registrationNumber: string): number {
  return mockDb().cars.find((car) => car.registrationNumber === registrationNumber)!.id;
}

/** The mocks behave like the backend, through the same generated clients the app uses. */
describe('API mocks', () => {
  let catalog: CatalogService;
  let reservations: ReservationsService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    catalog = TestBed.inject(CatalogService);
    reservations = TestBed.inject(ReservationsService);
  });

  it('lists only cars free in [from, to), with the price (RB-01, RB-03, RB-06)', async () => {
    const result = await call(
      catalog.searchCars({ from: inDays(4), to: inDays(5), pageSize: 100 }),
    );

    expect(result.items.some((car) => car.id === carId('WA 105AA'))).toBe(false);
    expect(result.items.some((car) => car.model === 'Touran')).toBe(false);
    expect(result.items.every((car) => car.days === 1 && car.totalPrice === car.dailyRate)).toBe(
      true,
    );
  });

  it('creates a reservation once per period and requires the terms (RB-04, RB-28)', async () => {
    const request = {
      carId: carId('WA 103AA'),
      startAt: inDays(10),
      endAt: inDays(12),
      acceptTerms: true,
    };

    const created = await call(reservations.createReservation(request));
    const overlap = await errorOf(reservations.createReservation(request));
    const noTerms = await errorOf(
      reservations.createReservation({
        ...request,
        startAt: inDays(20),
        endAt: inDays(21),
        acceptTerms: false,
      }),
    );

    expect(created.status).toBe('PendingPayment');
    expect(created.number).toMatch(/^R-\d{4}-\d{6}$/);
    expect(created.days).toBe(2);
    expect(overlap).toEqual({ status: 409, code: 'Reservations.Overlap' });
    expect(noTerms).toEqual({ status: 400, code: 'Reservations.TermsNotAccepted' });
  });

  it('does not book a car blocked by a late return (RB-27)', async () => {
    const result = await errorOf(
      reservations.createReservation({
        carId: carId('WA 114AA'),
        startAt: inDays(30),
        endAt: inDays(31),
        acceptTerms: true,
      }),
    );

    expect(result).toEqual({ status: 409, code: 'Reservations.CarStillRented' });
  });

  it('pays the balance once, however often "Pay" is clicked (RB-20, RB-29)', async () => {
    const pending = mockDb().reservations.find((r) => r.status === 'PendingPayment')!;

    await call(reservations.payReservation(pending.id));
    const again = await call(reservations.payReservation(pending.id));

    expect(again.status).toBe('Confirmed');
    expect(again.balance).toBe(0);
    expect(pending.payments).toHaveLength(1);
  });

  it('does not issue a car that is still out on another rental (RB-26)', async () => {
    const waiting = mockDb().reservations.find(
      (r) => r.status === 'Confirmed' && r.carId === carId('WA 114AA'),
    )!;

    const result = await errorOf(
      reservations.issueCar(waiting.id, { mileage: 99_000, energyLevel: 100, note: null }),
    );

    expect(result).toEqual({ status: 409, code: 'Reservations.CarStillRented' });
  });

  it('issues a confirmed reservation and records the protocol', async () => {
    const confirmed = mockDb().reservations.find(
      (r) => r.status === 'Confirmed' && r.carId === carId('WA 108AA'),
    )!;
    const details = await call(reservations.getStaffReservation(confirmed.id));

    const issued = await call(
      reservations.issueCar(confirmed.id, {
        mileage: details.car.mileage + 10,
        energyLevel: 90,
        note: null,
      }),
    );
    const again = await errorOf(
      reservations.issueCar(confirmed.id, {
        mileage: details.car.mileage + 10,
        energyLevel: 90,
        note: null,
      }),
    );

    expect(issued.status).toBe('CarIssued');
    expect(issued.handoverProtocols.at(-1)?.kind).toBe('Issue');
    expect(again).toEqual({ status: 409, code: 'Reservations.CannotIssue' });
  });

  it('extends a late return with a penalty and restores "car issued" (RB-17, RB-31)', async () => {
    const late = mockDb().reservations.find((r) => r.status === 'LateReturn')!;
    const before = await call(reservations.getStaffReservation(late.id));

    const extended = await call(
      reservations.extendReservationTerm(late.id, {
        endAt: inDays(0.15),
        penaltyAmount: 150,
        penaltyReason: 'Brak kontaktu',
      }),
    );

    expect(extended.status).toBe('CarIssued');
    expect(extended.totalPrice).toBeGreaterThan(before.totalPrice);
    expect(extended.penaltyAmount).toBe(150);
    expect(extended.balance).toBe(extended.totalPrice + 150 - before.totalPrice);
    expect(extended.history.at(-1)?.event).toBe('TermExtended');
  });

  it('offers and assigns a replacement car of the same category and transmission (RB-27, RB-28)', async () => {
    const waiting = mockDb().reservations.find(
      (r) => r.status === 'Confirmed' && r.carId === carId('WA 114AA'),
    )!;

    const candidates = await call(reservations.listReplacementCars(waiting.id));
    const replaced = await call(
      reservations.replaceReservationCar(waiting.id, { carId: candidates[0]!.id }),
    );

    expect(candidates.length).toBeGreaterThan(0);
    expect(
      candidates.every((car) => car.category === 'Premium' && car.transmission === 'Automatic'),
    ).toBe(true);
    expect(replaced.car.id).toBe(candidates[0]!.id);
    expect(replaced.history.at(-1)?.event).toBe('CarReplaced');
  });

  it('lists conflicts by kind and shows them on the dashboard (RB-27, RB-30)', async () => {
    const conflicts = await call(reservations.listReservationConflicts());
    const dashboard = await call(reservations.getStaffDashboard());

    expect(conflicts.map((conflict) => conflict.kind)).toContain('BlockingRental');
    expect(dashboard.attention.conflicts.count).toBe(conflicts.length);
    expect(dashboard.attention.lateReturns.count).toBeGreaterThan(0);
    expect(dashboard.attention.outstandingBalances.count).toBeGreaterThan(0);
  });

  it('answers 404 for reservations of other customers', async () => {
    const othersReservation = mockDb().reservations.find((r) => r.customerId === 1002)!;

    const result = await errorOf(reservations.getReservation(othersReservation.id));

    expect(result).toEqual({ status: 404, code: 'Reservations.NotFound' });
  });

  it('applies a new daily rate to price previews but not to existing reservations (RB-07)', async () => {
    const categories = TestBed.inject(CategoriesService);
    const db = mockDb();
    const suv = db.categories.find((category) => category.name === 'SUV')!;
    const existing = db.reservations.find(
      (r) => db.cars.find((c) => c.id === r.carId)!.categoryId === suv.id,
    )!;
    const rateBefore = existing.dailyRate;

    const updated = await call(categories.changeCategoryDailyRate(suv.id, { dailyRate: 300 }));
    const preview = await call(
      TestBed.inject(CatalogExtrasService).getPricePreview({
        categoryId: suv.id,
        from: inDays(1),
        to: inDays(3),
      }),
    );

    expect(updated.dailyRate).toBe(300);
    expect(preview).toEqual({ days: 2, dailyRate: 300, totalPrice: 600 });
    expect(existing.dailyRate).toBe(rateBefore);
  });
});
