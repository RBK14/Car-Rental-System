import { openApp } from '@testing/app-testing';
import { screen } from '@testing-library/angular';

describe('FleetPage', () => {
  it('lists the cars of the fleet without asking for a period', async () => {
    await openApp('/samochody');

    expect(await screen.findByRole('heading', { name: 'Nasze samochody' })).toBeInTheDocument();
    const cards = await screen.findAllByRole('link', { name: /Szczegóły samochodu/ });
    expect(cards.length).toBeGreaterThan(0);
    expect(
      screen.queryByRole('heading', { name: 'Wybierz termin wynajmu' }),
    ).not.toBeInTheDocument();
  });

  it('has the details of every car in its panel', async () => {
    await openApp('/samochody');

    await screen.findAllByRole('link', { name: /Szczegóły samochodu/ });
    const cards = screen.getAllByRole('heading', { level: 3 });
    expect(screen.getAllByText('Napęd', { selector: 'dt' }).length).toBe(cards.length);
  });

  it('leads to the search from the navigation', async () => {
    await openApp('/samochody');

    expect(await screen.findAllByRole('link', { name: 'Zarezerwuj' })).not.toHaveLength(0);
    expect(screen.getAllByRole('link', { name: 'Zarezerwuj' })[0]).toHaveAttribute(
      'href',
      '/zarezerwuj',
    );
  });
});
