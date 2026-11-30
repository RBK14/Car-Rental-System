import { mockDb } from '@mocks/db/mock-db';
import { openApp } from '@testing/app-testing';
import { screen, waitFor, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

function carId(registrationNumber: string): number {
  return mockDb().cars.find((car) => car.registrationNumber === registrationNumber)!.id;
}

describe('FleetCarsPage', () => {
  it('shows the fleet with filters in the URL', async () => {
    const { router } = await openApp('/panel/samochody', { roles: ['Staff'] });

    expect(await screen.findByText('WA 106AA')).toBeInTheDocument();
    await userEvent.selectOptions(screen.getByLabelText('Paliwo'), 'Electric');

    await waitFor(() => expect(router.url).toBe('/panel/samochody?paliwo=Electric'));
    expect(await screen.findByText('WA 116AA')).toBeInTheDocument();
    expect(screen.queryByText('WA 106AA')).not.toBeInTheDocument();
  });

  it('shows the status that follows from reservations (CRS-111)', async () => {
    await openApp('/panel/samochody?szukaj=WA%20109AA', { roles: ['Staff'] });

    const row = (await screen.findByText('WA 109AA')).closest('tr')!;
    expect(within(row).getByText('Wynajęty')).toBeInTheDocument();
  });
});

describe('FleetCarPage', () => {
  it('offers the models of the chosen make and clears the model when the make changes', async () => {
    await openApp('/panel/flota/nowy', { roles: ['Staff'] });
    const make = await screen.findByLabelText('Marka');
    await waitFor(() => expect(make.querySelectorAll('option').length).toBeGreaterThan(1));

    await userEvent.selectOptions(make, 'Toyota');
    const model = screen.getByLabelText('Model');
    await waitFor(() =>
      expect(screen.getByRole('option', { name: 'Corolla' })).toBeInTheDocument(),
    );
    await userEvent.selectOptions(model, 'Corolla');

    await userEvent.selectOptions(make, 'Skoda');
    expect(model).toHaveValue('');
    await waitFor(() =>
      expect(screen.queryByRole('option', { name: 'Corolla' })).not.toBeInTheDocument(),
    );
  });

  it('loads a car and saves its changes', async () => {
    const id = carId('WA 106AA');
    await openApp(`/panel/flota/${id}`, { roles: ['Staff'] });
    const mileage = await screen.findByLabelText('Przebieg (km)');
    await waitFor(() => expect(mileage).toHaveValue(22_000));

    await userEvent.clear(mileage);
    await userEvent.type(mileage, '23500');
    await userEvent.click(screen.getByRole('button', { name: 'Zapisz zmiany' }));

    await waitFor(() => expect(mockDb().cars.find((car) => car.id === id)?.mileage).toBe(23_500));
  });

  it('requires a reason to make a car unavailable (RB-11)', async () => {
    const id = carId('WA 107AA');
    await openApp(`/panel/flota/${id}`, { roles: ['Staff'] });

    await userEvent.selectOptions(await screen.findByLabelText('Nowy status'), 'Unavailable');
    await userEvent.click(screen.getByRole('button', { name: 'Zmień status' }));
    expect(mockDb().cars.find((car) => car.id === id)?.status).toBe('Available');

    await userEvent.selectOptions(screen.getByLabelText('Powód niedostępności'), 'Service');
    await userEvent.click(screen.getByRole('button', { name: 'Zmień status' }));

    await waitFor(() => {
      const car = mockDb().cars.find((item) => item.id === id);
      expect(car?.status).toBe('Unavailable');
      expect(car?.unavailableReason).toBe('Service');
    });
  });

  it('checks the photo before uploading it', async () => {
    await openApp(`/panel/flota/${carId('WA 106AA')}`, { roles: ['Staff'] });
    const input = await screen.findByLabelText('JPEG, PNG lub WebP, do 5 MB.');

    await userEvent.upload(input, new File(['gif'], 'auto.gif', { type: 'image/gif' }), {
      applyAccept: false,
    });

    expect(screen.getByRole('button', { name: 'Wgraj zdjęcie' })).toBeDisabled();
  });
});
