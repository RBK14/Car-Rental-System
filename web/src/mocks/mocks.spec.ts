import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { CatalogService } from '@api/draft/catalog/catalog.service';
import { CategoriesService } from '@api/draft/categories/categories.service';
import type { DriverDetails } from '@api/draft/model';
import { ReservationsService } from '@api/draft/reservations/reservations.service';
import { StaffReservationsService } from '@api/draft/staff-reservations/staff-reservations.service';
import { firstValueFrom } from 'rxjs';
import { mockDb } from './db/mock-db';

const DAY = 24 * 60 * 60 * 1000;

const driver: DriverDetails = {
  firstName: 'Jan',
  lastName: 'Kowalski',
  email: 'jan.kowalski@example.com',
  phoneNumber: '+48 501 222 333',
  dateOfBirth: '1990-05-14',
  address: 'ul. Przykładowa 1, Warszawa',
  drivingLicenceNumber: '01234/12/3456',
  drivingLicenceIssuedAt: '2010-06-01',
};

function inDays(days: number): string {
  return new Date(Date.now() + days * DAY).toISOString();
}

async function statusOf(request: Promise<unknown>): Promise<{ status: number; code: string }> {
  try {
    await request;
    return { status: 200, code: '' };
  } catch (error) {
    const response = error as HttpErrorResponse;
    return { status: response.status, code: (response.error as { code: string }).code };
  }
}

/** The mocks behave like the backend will, through the same generated clients the app uses. */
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

  it('lists only cars free in the period, with a quote (RB-01, RB-06)', async () => {
    const golf = mockDb().cars.find((car) => car.registrationNumber === 'WA 105AA')!;

    const result = await firstValueFrom(
      catalog.searchCatalogCars({ startAt: inDays(4), endAt: inDays(5), pageSize: 100 }),
    );

    expect(result.items.some((car) => car.id === golf.id)).toBe(false);
    expect(result.items.every((car) => car.quote?.days === 1)).toBe(true);
    expect(result.items.some((car) => car.model === 'Touran')).toBe(false);
  });

  it('rejects a second reservation of the same car and period (RB-04)', async () => {
    const yaris = mockDb().cars.find((car) => car.registrationNumber === 'WA 101AA')!;
    const request = { carId: yaris.id, startAt: inDays(10), endAt: inDays(12), driver };

    const created = await firstValueFrom(reservations.createReservation(request));
    const conflict = await statusOf(firstValueFrom(reservations.createReservation(request)));

    expect(created.status).toBe('PendingPayment');
    expect(created.allowedActions).toEqual(['Pay', 'Cancel']);
    expect(conflict).toEqual({ status: 409, code: 'Reservations.CarNotAvailable' });
  });

  it('confirms a reservation once, however often it is paid (RB-20)', async () => {
    const pending = mockDb().reservations.find((r) => r.status === 'PendingPayment')!;
    const headers = { 'Idempotency-Key': crypto.randomUUID() };

    await firstValueFrom(reservations.payForReservation(pending.id, headers));
    const again = await firstValueFrom(reservations.payForReservation(pending.id, headers));

    expect(again.status).toBe('Confirmed');
    expect(again.history.filter((entry) => entry.event === 'Paid')).toHaveLength(1);
  });

  it('issues a car only with the current version and a mileage that does not go down', async () => {
    const confirmed = mockDb().reservations.find(
      (r) => r.status === 'Confirmed' && r.customerId === 1003,
    )!;
    const details = await firstValueFrom(staff.getStaffReservation(confirmed.id));

    const stale = await statusOf(
      firstValueFrom(
        staff.issueCar(confirmed.id, {
          mileage: details.carMileage,
          energyLevel: 100,
          version: details.version - 1,
        }),
      ),
    );
    const lowerMileage = await statusOf(
      firstValueFrom(
        staff.issueCar(confirmed.id, {
          mileage: details.carMileage - 1,
          energyLevel: 100,
          version: details.version,
        }),
      ),
    );
    const issued = await firstValueFrom(
      staff.issueCar(confirmed.id, {
        mileage: details.carMileage + 10,
        energyLevel: 90,
        version: details.version,
      }),
    );

    expect(stale).toEqual({ status: 409, code: 'Reservations.ConcurrentModification' });
    expect(lowerMileage).toEqual({ status: 409, code: 'Reservations.MileageDecreased' });
    expect(issued.status).toBe('CarIssued');
    expect(issued.allowedActions).toContain('Return');
    expect(issued.handovers.at(-1)?.performedBy).toBeTruthy();
  });

  it('answers 404 for reservations of other customers', async () => {
    const othersReservation = mockDb().reservations.find((r) => r.customerId === 1002)!;

    const result = await statusOf(
      firstValueFrom(reservations.getMyReservation(othersReservation.id)),
    );

    expect(result).toEqual({ status: 404, code: 'Reservations.NotFound' });
  });

  it('applies a new daily rate to price previews but not to existing reservations (RB-07)', async () => {
    const categories = TestBed.inject(CategoriesService);
    const db = mockDb();
    const suv = db.categories.find((category) => category.name === 'SUV')!;
    const existing = db.reservations.find(
      (r) => db.cars.find((c) => c.id === r.carId)!.categoryId === suv.id,
    )!;
    const priceBefore = existing.totalPrice;

    await firstValueFrom(
      categories.updateCategoryRate(suv.id, { dailyRate: 300, version: suv.version }),
    );
    const preview = await firstValueFrom(
      catalog.getPricePreview({ categoryId: suv.id, from: inDays(1), to: inDays(3) }),
    );
    const staffList = await firstValueFrom(categories.listStaffCategories());

    expect(preview).toEqual({ days: 2, dailyRate: 300, totalPrice: 600 });
    expect(staffList.find((category) => category.id === suv.id)?.dailyRate).toBe(300);
    expect(existing.totalPrice).toBe(priceBefore);
  });
});
