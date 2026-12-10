import { mockDb } from '@mocks/db/mock-db';
import { momentInDays, openApp } from '@testing/app-testing';
import { screen, waitFor } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

function carId(registrationNumber: string): number {
  return mockDb().cars.find((car) => car.registrationNumber === registrationNumber)!.id;
}

function reservationOf(registrationNumber: string, status: string) {
  const id = carId(registrationNumber);
  return mockDb().reservations.find((item) => item.carId === id && item.status === status)!;
}

describe('BookingSummaryPage', () => {
  const period = `od=${momentInDays(20)}&do=${momentInDays(23)}`;

  it('needs the terms, then creates the reservation and shows its number', async () => {
    const before = mockDb().reservations.length;
    const { router } = await openApp(`/rezerwacja/${carId('WA 106AA')}?${period}`, {
      roles: ['Customer'],
    });

    expect(await screen.findByText('Toyota Corolla lub podobny')).toBeInTheDocument();
    expect(screen.getByText('+48 501 222 333')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Potwierdź rezerwację' }));
    expect(
      screen.getByText('Zaakceptuj regulamin, żeby zarezerwować samochód.'),
    ).toBeInTheDocument();
    // The keyboard and screen reader user lands on the checkbox, which reads the error.
    await waitFor(() => expect(screen.getByRole('checkbox')).toHaveFocus());
    expect(screen.getByRole('checkbox')).toHaveAccessibleDescription(
      'Zaakceptuj regulamin, żeby zarezerwować samochód.',
    );
    expect(mockDb().reservations).toHaveLength(before);

    await userEvent.click(screen.getByRole('checkbox'));
    await userEvent.click(screen.getByRole('button', { name: 'Potwierdź rezerwację' }));

    await waitFor(() => expect(mockDb().reservations).toHaveLength(before + 1));
    const created = mockDb().reservations.at(-1)!;
    await waitFor(() => expect(router.url).toBe(`/konto/rezerwacje/${created.id}`));
    expect(await screen.findByText(`Utworzono rezerwację ${created.number}`)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Przejdź do płatności/ })).toBeInTheDocument();
  });

  it('sends the customer back to the search when the car got taken (409)', async () => {
    // WA 112AA is reserved from in two hours for four days.
    await openApp(`/rezerwacja/${carId('WA 112AA')}?od=${momentInDays(1)}&do=${momentInDays(2)}`, {
      roles: ['Customer'],
    });

    expect(await screen.findByText('Samochód jest już zajęty w tym terminie')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Potwierdź rezerwację' })).toBeDisabled();
    expect(screen.getAllByRole('link', { name: 'Wróć do wyszukiwania' })[0]).toHaveAttribute(
      'href',
      expect.stringContaining('/zarezerwuj?od='),
    );
  });

  it('goes back to the search without a period', async () => {
    const { router } = await openApp(`/rezerwacja/${carId('WA 106AA')}`, { roles: ['Customer'] });

    await waitFor(() => expect(router.url).toBe('/zarezerwuj'));
  });
});

describe('PaymentPage', () => {
  it('pays the balance once and confirms', async () => {
    const reservation = reservationOf('WA 105AA', 'PendingPayment');
    await openApp(`/rezerwacja/platnosc/${reservation.id}`, { roles: ['Customer'] });

    const pay = await screen.findByRole('button', { name: 'Zapłać' });
    expect(screen.getByText('Płatność testowa')).toBeInTheDocument();
    await userEvent.dblClick(pay);

    expect(await screen.findByRole('heading', { name: 'Płatność przyjęta' })).toHaveFocus();
    expect(reservation.payments).toHaveLength(1);
    expect(reservation.status).toBe('Confirmed');
  });

  it('confirms at once when nothing is due', async () => {
    const reservation = reservationOf('WA 112AA', 'Confirmed');
    await openApp(`/rezerwacja/platnosc/${reservation.id}`, { roles: ['Customer'] });

    expect(await screen.findByRole('heading', { name: 'Płatność przyjęta' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Zapłać' })).not.toBeInTheDocument();
  });
});
