import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { mockDb } from '@mocks/db/mock-db';
import { openApp } from '@testing/app-testing';
import { screen, waitFor, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

function reservationOf(registrationNumber: string, status: string) {
  const db = mockDb();
  const car = db.cars.find((item) => item.registrationNumber === registrationNumber)!;
  return db.reservations.find((item) => item.carId === car.id && item.status === status)!;
}

function openAsCustomer(url: string) {
  const dialog = { open: vi.fn(async () => true) };
  return openApp(url, {
    roles: ['Customer'],
    providers: [{ provide: ConfirmDialog, useValue: dialog }],
  }).then((app) => ({ ...app, dialog }));
}

describe('MyReservationsPage', () => {
  it('splits the reservations into tabs with counts in the URL', async () => {
    const { router } = await openAsCustomer('/konto/rezerwacje');

    const active = await screen.findByRole('tab', { name: /Aktywne/, selected: true });
    await waitFor(() => expect(active).toHaveTextContent('2'));
    expect(await screen.findAllByRole('link', { name: /Szczegóły rezerwacji/ })).toHaveLength(2);

    await userEvent.click(screen.getByRole('tab', { name: /Historia/ }));

    await waitFor(() => expect(router.url).toBe('/konto/rezerwacje?grupa=history'));
    await waitFor(() =>
      expect(screen.getAllByRole('link', { name: /Szczegóły rezerwacji/ })).toHaveLength(1),
    );
    expect(screen.queryByRole('button', { name: 'Anuluj' })).not.toBeInTheDocument();
  });

  it('offers paying and cancelling by status', async () => {
    const pending = reservationOf('WA 105AA', 'PendingPayment');
    await openAsCustomer('/konto/rezerwacje');

    const card = (await screen.findByText(pending.number)).closest(
      'app-reservation-card',
    ) as HTMLElement;
    expect(within(card).getByRole('link', { name: 'Zapłać' })).toHaveAttribute(
      'href',
      `/rezerwacja/platnosc/${pending.id}`,
    );
    await userEvent.click(within(card).getByRole('button', { name: 'Anuluj' }));

    await waitFor(() => expect(pending.status).toBe('Cancelled'));
  });
});

describe('MyReservationPage', () => {
  it('cancels after confirmation (RB-22) and shows the new status', async () => {
    const confirmed = reservationOf('WA 112AA', 'Confirmed');
    const { dialog } = await openAsCustomer(`/konto/rezerwacje/${confirmed.id}`);

    await userEvent.click(await screen.findByRole('button', { name: 'Anuluj rezerwację' }));

    expect(dialog.open).toHaveBeenCalledWith(expect.objectContaining({ tone: 'danger' }));
    await waitFor(() => expect(confirmed.status).toBe('Cancelled'));
    expect(await screen.findByText('Anulowana')).toBeInTheDocument();
  });

  it('shows the assigned car and the history from the reservation (CRS-112)', async () => {
    const confirmed = reservationOf('WA 112AA', 'Confirmed');
    await openAsCustomer(`/konto/rezerwacje/${confirmed.id}`);

    const history = await screen.findByRole('list', { name: /Historia/ });
    expect(within(history).getByText('Utworzono rezerwację')).toBeInTheDocument();
    expect(within(history).getByText('Opłacono')).toBeInTheDocument();
    expect(screen.queryByText('Samochód z rezerwacji')).not.toBeInTheDocument();
  });

  it('shows the balance to top up after a penalty', async () => {
    const completed = mockDb().reservations.find((item) => item.penaltyAmount > 0)!;
    completed.customerId = 1001;
    await openAsCustomer(`/konto/rezerwacje/${completed.id}`);

    expect(await screen.findByRole('link', { name: /Dopłać saldo/ })).toBeInTheDocument();
    expect(screen.getByText('Do dopłaty')).toBeInTheDocument();
  });

  it("does not reveal another customer's reservation (WN-05)", async () => {
    const other = reservationOf('WA 109AA', 'CarIssued');
    await openAsCustomer(`/konto/rezerwacje/${other.id}`);

    expect(
      await screen.findByRole('heading', { name: 'Nie znaleziono rezerwacji' }),
    ).toBeInTheDocument();
  });
});

describe('ProfilePage', () => {
  it('saves the account data and goes back to the booking', async () => {
    const returnUrl = '/rezerwacja/6?od=2026-12-01T10:00&do=2026-12-03T10:00';
    const { router, auth } = await openAsCustomer(
      `/konto?returnUrl=${encodeURIComponent(returnUrl)}`,
    );
    const phone = await screen.findByLabelText('Telefon');
    await waitFor(() => expect(phone).toHaveValue('+48 501 222 333'));
    expect(screen.getByLabelText('Adres e-mail')).toHaveAttribute('readonly');

    await userEvent.clear(phone);
    await userEvent.type(phone, 'abc');
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz' }));
    await waitFor(() => expect(phone).toHaveAttribute('aria-invalid', 'true'));

    await userEvent.clear(phone);
    await userEvent.type(phone, '+48 600 700 800');
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz' }));

    await waitFor(() => expect(router.url).toBe(returnUrl));
    expect(mockDb().users.find((user) => user.id === 1001)?.phoneNumber).toBe('+48 600 700 800');
    expect(auth.refresh).toHaveBeenCalled();
  });
});
