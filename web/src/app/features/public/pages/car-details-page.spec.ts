import { mockDb } from '@mocks/db/mock-db';
import { momentInDays, openApp } from '@testing/app-testing';
import { screen, within } from '@testing-library/angular';

function carId(registrationNumber: string): number {
  return mockDb().cars.find((car) => car.registrationNumber === registrationNumber)!.id;
}

describe('CarDetailsPage', () => {
  it('shows the price of the period and books with the same period', async () => {
    const from = momentInDays(10);
    const to = momentInDays(13);
    const id = carId('WA 106AA');
    await openApp(`/samochody/${id}?od=${from}&do=${to}`);

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Toyota Corolla' }),
    ).toBeInTheDocument();
    expect(screen.getByText('Toyota Corolla lub podobny')).toBeInTheDocument();
    expect(screen.getByText('× 3')).toBeInTheDocument();
    // The navigation and the footer also link to "Zarezerwuj" (the search).
    const main = within(screen.getByRole('main'));
    expect(main.getByRole('link', { name: /Zarezerwuj/ })).toHaveAttribute(
      'href',
      `/rezerwacja/${id}?od=${from}&do=${to}`,
    );
  });

  it('blocks booking when the car is taken in the period', async () => {
    // WA 112AA is reserved from in two hours for four days (mock data).
    await openApp(`/samochody/${carId('WA 112AA')}?od=${momentInDays(1)}&do=${momentInDays(2)}`);

    expect(await screen.findByText('Samochód jest zajęty w tym terminie')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Zarezerwuj' })).toBeDisabled();
    expect(screen.getByRole('link', { name: 'Pokaż dostępne samochody' })).toBeInTheDocument();
  });

  it('says when the car does not exist', async () => {
    await openApp(`/samochody/9999?od=${momentInDays(1)}&do=${momentInDays(2)}`);

    expect(
      await screen.findByRole('heading', { name: 'Nie znaleziono samochodu' }),
    ).toBeInTheDocument();
  });

  it('asks for a period without one', async () => {
    await openApp(`/samochody/${carId('WA 106AA')}`);

    expect(
      await screen.findByRole('heading', { name: 'Wybierz termin, żeby zobaczyć cenę' }),
    ).toBeInTheDocument();
  });
});
