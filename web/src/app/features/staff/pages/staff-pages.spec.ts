import { InteractivityChecker } from '@angular/cdk/a11y';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { mockDb } from '@mocks/db/mock-db';
import { openApp } from '@testing/app-testing';
import { screen, waitFor, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

function reservationId(registrationNumber: string, status: string): number {
  const db = mockDb();
  const car = db.cars.find((item) => item.registrationNumber === registrationNumber)!;
  return db.reservations.find((item) => item.carId === car.id && item.status === status)!.id;
}

function statusOf(id: number): string | undefined {
  return mockDb().reservations.find((item) => item.id === id)?.status;
}

function openAsStaff(url: string) {
  return openApp(url, {
    roles: ['Staff'],
    providers: [
      { provide: ConfirmDialog, useValue: { open: vi.fn(async () => true) } },
      // jsdom has no layout, so the dialog's focus trap would find nothing focusable.
      {
        provide: InteractivityChecker,
        useValue: {
          isFocusable: () => true,
          isTabbable: () => true,
          isVisible: () => true,
          isDisabled: () => false,
        },
      },
    ],
  });
}

describe('ReservationsPage', () => {
  it('filters by status tab with counts in the URL', async () => {
    const { router } = await openAsStaff('/panel/rezerwacje');

    const late = await screen.findByRole('tab', { name: /Opóźniony zwrot/ });
    await waitFor(() => expect(late).toHaveTextContent('1'));
    await userEvent.click(late);

    await waitFor(() => expect(router.url).toBe('/panel/rezerwacje?status=LateReturn'));
    expect(await screen.findByText('Seria 3', { exact: false })).toBeInTheDocument();
  });

  it('shows the cars to take back in the returns view', async () => {
    await openAsStaff('/panel/zwroty');

    expect(
      await screen.findByRole('tab', { name: /Samochód wydany/, selected: true }),
    ).toBeInTheDocument();
    expect(screen.getByRole('tab', { name: /Opóźniony zwrot/ })).toBeInTheDocument();
    expect(await screen.findByRole('link', { name: 'Przyjmij zwrot' })).toBeInTheDocument();
  });
});

describe('ReservationDetailsPage', () => {
  it('offers the actions of the status and marks a no-show', async () => {
    const id = reservationId('WA 108AA', 'Confirmed');
    await openAsStaff(`/panel/rezerwacje/${id}`);

    expect(await screen.findByRole('link', { name: 'Wydaj samochód' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Przyjmij zwrot' })).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Oznacz jako nieodebraną' }));

    await waitFor(() => expect(statusOf(id)).toBe('NoShow'));
    await waitFor(() =>
      expect(
        screen.queryByRole('button', { name: 'Oznacz jako nieodebraną' }),
      ).not.toBeInTheDocument(),
    );
  });

  it('shows the refusal of the backend and reloads (409)', async () => {
    const id = reservationId('WA 112AA', 'Confirmed');
    await openAsStaff(`/panel/rezerwacje/${id}`);

    await userEvent.click(await screen.findByRole('button', { name: 'Oznacz jako nieodebraną' }));

    expect(await screen.findByRole('alert')).toBeInTheDocument();
    expect(statusOf(id)).toBe('Confirmed');
  });

  it('extends a late rental: a penalty needs its reason', async () => {
    const id = reservationId('WA 114AA', 'LateReturn');
    // The car is booked right after the late rental; free it so the extension has room (RB-27).
    const next = reservationId('WA 114AA', 'Confirmed');
    mockDb().reservations.splice(
      mockDb().reservations.findIndex((item) => item.id === next),
      1,
    );
    await openAsStaff(`/panel/rezerwacje/${id}`);
    await userEvent.click(await screen.findByRole('button', { name: 'Wydłuż termin' }));

    const dialog = await screen.findByRole('dialog');
    const date = within(dialog).getByLabelText('Nowa data zwrotu');
    await userEvent.clear(date);
    await userEvent.type(date, new Date(Date.now() + 3 * 86_400_000).toISOString().slice(0, 10));
    await userEvent.type(within(dialog).getByLabelText('Kara (zł, opcjonalnie)'), '150');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Wydłuż termin' }));
    expect(within(dialog).getByText(/Podaj kwotę i powód kary/)).toBeInTheDocument();

    await userEvent.type(within(dialog).getByLabelText('Powód kary'), 'Zwrot po terminie');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Wydłuż termin' }));

    await waitFor(() => expect(statusOf(id)).toBe('CarIssued'));
    expect(mockDb().reservations.find((item) => item.id === id)?.penaltyAmount).toBe(150);
  });

  it('replaces the car with one of the same category and gearbox', async () => {
    const id = reservationId('WA 114AA', 'Confirmed');
    const before = mockDb().reservations.find((item) => item.id === id)!.carId;
    await openAsStaff(`/panel/rezerwacje/${id}`);
    await userEvent.click(await screen.findByRole('button', { name: 'Zamień auto' }));

    const dialog = await screen.findByRole('dialog');
    const options = await within(dialog).findAllByRole('radio');
    await userEvent.click(options[0]!);
    await userEvent.click(within(dialog).getByRole('button', { name: 'Zamień auto' }));

    await waitFor(() =>
      expect(mockDb().reservations.find((item) => item.id === id)!.carId).not.toBe(before),
    );
  });
});

describe('HandoverPage', () => {
  it('offers the car replacement when the car is still rented (RB-26)', async () => {
    const id = reservationId('WA 114AA', 'Confirmed');
    await openAsStaff(`/panel/rezerwacje/${id}/wydanie`);

    expect(await screen.findByText('Poziom paliwa')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Wydaj samochód' }));

    expect(
      await screen.findByRole('link', { name: 'Przejdź do zamiany auta' }),
    ).toBeInTheDocument();
    expect(statusOf(id)).toBe('Confirmed');
  });

  it("refuses an issue mileage below the car's recorded mileage", async () => {
    const db = mockDb();
    const inRental = new Set(
      db.reservations
        .filter((item) => item.status === 'CarIssued' || item.status === 'LateReturn')
        .map((item) => item.carId),
    );
    const reservation = db.reservations.find(
      (item) => item.status === 'Confirmed' && !inRental.has(item.carId),
    )!;
    db.cars.find((car) => car.id === reservation.carId)!.mileage = 29_000;
    await openAsStaff(`/panel/rezerwacje/${reservation.id}/wydanie`);
    const mileage = await screen.findByLabelText('Przebieg (km)');

    await userEvent.clear(mileage);
    await userEvent.type(mileage, '100');
    await userEvent.click(screen.getByRole('button', { name: 'Wydaj samochód' }));

    expect(
      await screen.findByText(
        'Przebieg przy wydaniu nie może być mniejszy niż ostatni zapisany przebieg samochodu.',
      ),
    ).toBeInTheDocument();
    expect(statusOf(reservation.id)).toBe('Confirmed');
  });

  it('refuses a lower mileage and takes the car back with "wymaga serwisu"', async () => {
    const id = reservationId('WA 109AA', 'CarIssued');
    const { router } = await openAsStaff(`/panel/rezerwacje/${id}/zwrot`);
    const mileage = await screen.findByLabelText('Przebieg (km)');
    await waitFor(() => expect(Number((mileage as HTMLInputElement).value)).toBeGreaterThan(0));

    await userEvent.clear(mileage);
    await userEvent.type(mileage, '10');
    await userEvent.click(screen.getByRole('button', { name: 'Przyjmij zwrot' }));
    expect(await screen.findByText(/przebieg/i, { selector: 'app-alert *' })).toBeInTheDocument();

    await userEvent.clear(mileage);
    await userEvent.type(mileage, '99000');
    await userEvent.click(screen.getByRole('checkbox', { name: 'Samochód wymaga serwisu' }));
    await userEvent.click(screen.getByRole('button', { name: 'Przyjmij zwrot' }));

    await waitFor(() => expect(statusOf(id)).toBe('Completed'));
    await waitFor(() => expect(router.url).toBe(`/panel/rezerwacje/${id}`));
  });

  it('goes back to the details when the status does not allow the form', async () => {
    const id = reservationId('WA 102AA', 'Completed');
    const { router } = await openAsStaff(`/panel/rezerwacje/${id}/wydanie`);

    await waitFor(() => expect(router.url).toBe(`/panel/rezerwacje/${id}`));
    expect(await screen.findByText('Tej rezerwacji nie można teraz wydać.')).toBeInTheDocument();
  });
});

describe('Dashboard and customers', () => {
  it('shows today and what needs attention', async () => {
    await openAsStaff('/panel');

    expect(await screen.findByText('Odbiory dziś')).toBeInTheDocument();
    expect(screen.getByText(/Konflikty: 1/)).toBeInTheDocument();
    expect(screen.getByText(/Opóźnione zwroty: 1/)).toBeInTheDocument();
  });

  it('finds a customer and opens their reservations', async () => {
    const { router } = await openAsStaff('/panel/klienci');

    await userEvent.type(await screen.findByLabelText(/Szukaj/), 'Nowak');
    await waitFor(() => expect(router.url).toBe('/panel/klienci?szukaj=Nowak'));
    await waitFor(() => expect(screen.queryByText('Jan Kowalski')).not.toBeInTheDocument());

    await userEvent.click(await screen.findByRole('link', { name: 'Szczegóły' }));
    expect(await screen.findByRole('heading', { name: /Rezerwacje \(\d+\)/ })).toBeInTheDocument();
  });

  it('narrows the customers to those with a debt (RB-30, CRS-118)', async () => {
    const { router } = await openAsStaff('/panel/klienci');
    const rowsBefore = (await screen.findAllByRole('link', { name: 'Szczegóły' })).length;

    await userEvent.selectOptions(screen.getByLabelText('Zaległość'), 'Z zaległością');

    await waitFor(() => expect(router.url).toBe('/panel/klienci?zaleglosc=tak'));
    await waitFor(() =>
      expect(screen.getAllByRole('link', { name: 'Szczegóły' }).length).toBeLessThan(rowsBefore),
    );
    for (const row of screen.getAllByRole('row').slice(1)) {
      expect(within(row).getByText(/zł/)).toBeInTheDocument();
    }
  });
});
