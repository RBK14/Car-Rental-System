import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { CatalogService } from '@api/draft/catalog/catalog.service';
import { CategoriesService } from '@api/draft/categories/categories.service';
import { ReservationsService } from '@api/draft/reservations/reservations.service';
import { StaffDashboardService } from '@api/draft/staff-dashboard/staff-dashboard.service';
import { StaffReservationsService } from '@api/draft/staff-reservations/staff-reservations.service';
import { firstValueFrom, type Observable } from 'rxjs';
import { mockDb } from './db/mock-db';

const DAY = 24 * 60 * 60 * 1000;

function inDays(days: number): string {
  return new Date(Date.now() + days * DAY).toISOString();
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

/** The mocks behave like the backend tasks describe, through the same generated clients the app uses. */
describe('API mocks', () => {
  let catalog: CatalogService;
  let reservations: ReservationsService;
  let staff: StaffReservationsService;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    catalog = TestBed.inject(CatalogService);
    reservations = TestBed.inject(ReservationsService);
    staff = TestBed.inject(StaffReservationsService);
  });

  it('lists only cars free in [from, to), with the price (RB-01, RB-03, RB-06)', async () => {
    const result = await call(
      catalog.searchCatalogCars({ from: inDays(4), to: inDays(5), pageSize: 100 }),
    );

    expect(result.items.some((car) => car.id === carId('WA 105AA'))).toBe(false);
    expect(result.items.some((car) => car.model === 'Touran')).toBe(false);
    expect(result.items.every((car) => car.quote?.days === 1)).toBe(true);
  });

  it('creates a reservation once per period and requires the terms (RB-04, RB-28)', async () => {
    const request = {
      carId: carId('WA 103AA'),
      startAt: inDays(10),
      endAt: inDays(12),
      termsAccepted: true,
    };

    const created = await call(reservations.createReservation(request));
    const overlap = await errorOf(reservations.createReservation(request));
    const noTerms = await errorOf(
      reservations.createReservation({
        ...request,
        startAt: inDays(20),
        endAt: inDays(21),
        termsAccepted: false,
      }),
    );

    expect(created.status).toBe('PendingPayment');
    expect(created.number).toMatch(/^R-\d{4}-\d{6}$/);
    expect(created.allowedActions).toEqual(['Pay', 'Cancel']);
    expect(overlap).toEqual({ status: 409, code: 'Reservations.Overlap' });
    expect(noTerms).toEqual({ status: 400, code: 'Reservations.TermsNotAccepted' });
  });

  it('pays the balance once, however often "Pay" is clicked (RB-20, RB-29)', async () => {
    const pending = mockDb().reservations.find((r) => r.status === 'PendingPayment')!;

    await call(reservations.payReservation(pending.id));
    const again = await call(reservations.payReservation(pending.id));

    expect(again.status).toBe('Confirmed');
    expect(again.balance).toBe(0);
    expect(again.payments).toHaveLength(1);
  });

  it('does not issue a car that is still out on another rental (RB-26)', async () => {
    const waiting = mockDb().reservations.find(
      (r) => r.status === 'Confirmed' && r.carId === carId('WA 114AA'),
    )!;

    const result = await errorOf(
      staff.issueCar(waiting.id, { mileage: 99_000, energyLevel: 100, version: waiting.version }),
    );

    expect(result).toEqual({ status: 409, code: 'Reservations.CarStillRented' });
  });

  it('issues a car only with the current version', async () => {
    const confirmed = mockDb().reservations.find(
      (r) => r.status === 'Confirmed' && r.carId === carId('WA 108AA'),
    )!;
    const details = await call(staff.getStaffReservation(confirmed.id));
    const handover = { mileage: details.carMileage + 10, energyLevel: 90 };

    const stale = await errorOf(
      staff.issueCar(confirmed.id, { ...handover, version: details.version - 1 }),
    );
    const issued = await call(
      staff.issueCar(confirmed.id, { ...handover, version: details.version }),
    );

    expect(stale).toEqual({ status: 409, code: 'Reservations.ConcurrentModification' });
    expect(issued.status).toBe('CarIssued');
    expect(issued.allowedActions).toContain('Return');
  });

  it('extends a late return with a penalty and restores "car issued" (RB-17, RB-31)', async () => {
    const late = mockDb().reservations.find((r) => r.status === 'LateReturn')!;
    const before = await call(staff.getStaffReservation(late.id));

    const extended = await call(
      staff.extendReservation(late.id, {
        endAt: inDays(0.15),
        penaltyAmount: 150,
        penaltyReason: 'Brak kontaktu',
        version: before.version,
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

    const candidates = await call(staff.listReplacementCars(waiting.id));
    const replaced = await call(
      staff.replaceCar(waiting.id, { carId: candidates[0]!.id, version: waiting.version }),
    );

    expect(candidates.length).toBeGreaterThan(0);
    expect(
      candidates.every((car) => car.categoryName === 'Premium' && car.transmission === 'Automatic'),
    ).toBe(true);
    expect(replaced.car.id).toBe(candidates[0]!.id);
    expect(replaced.history.at(-1)?.event).toBe('CarReplaced');
  });

  it('shows conflicts and outstanding balances on the dashboard (RB-27, RB-30)', async () => {
    const dashboard = await call(TestBed.inject(StaffDashboardService).getStaffDashboard());

    const reasons = dashboard.attention.map((item) => item.reason);
    expect(reasons).toContain('Conflict');
    expect(reasons).toContain('LateReturn');
    expect(reasons).toContain('OutstandingBalance');
  });

  it('answers 404 for reservations of other customers', async () => {
    const othersReservation = mockDb().reservations.find((r) => r.customerId === 1002)!;

    const result = await errorOf(reservations.getMyReservation(othersReservation.id));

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

    await call(categories.updateCategoryRate(suv.id, { dailyRate: 300 }));
    const preview = await call(
      catalog.getPricePreview({ categoryId: suv.id, from: inDays(1), to: inDays(3) }),
    );
    const staffList = await call(categories.listStaffCategories());

    expect(preview).toEqual({ days: 2, dailyRate: 300, totalPrice: 600 });
    expect(staffList.find((category) => category.id === suv.id)?.dailyRate).toBe(300);
    expect(existing.dailyRate).toBe(rateBefore);
  });
});
