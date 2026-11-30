import { mockDb } from '@mocks/db/mock-db';
import { momentInDays, openApp } from '@testing/app-testing';
import { screen, waitFor, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

describe('BookPage', () => {
  const period = `od=${momentInDays(10)}&do=${momentInDays(13)}`;

  it('asks for a period first, because the API needs one', async () => {
    await openApp('/zarezerwuj');

    expect(
      await screen.findByRole('heading', { name: 'Wybierz termin wynajmu' }),
    ).toBeInTheDocument();
    expect(screen.queryByRole('list', { name: /samoch/i })).not.toBeInTheDocument();
  });

  it('lists the cars free in the period with the price of the whole period', async () => {
    await openApp(`/zarezerwuj?${period}`);

    expect(await screen.findByText(/Znalezione samochody: \d+/)).toBeInTheDocument();
    const cards = await screen.findAllByRole('link', { name: /Szczegóły samochodu/ });
    expect(cards.length).toBeGreaterThan(0);
    expect(cards[0]).toHaveAttribute('href', expect.stringContaining(`od=${momentInDays(10)}`));
    expect(screen.getAllByText(/3 × doba, razem/).length).toBe(cards.length);
  });

  it('applies the filters through the URL', async () => {
    const { router } = await openApp(`/zarezerwuj?${period}`);
    await screen.findByText(/Znalezione samochody/);
    const db = mockDb();
    const suv = db.categories.find((category) => category.name === 'SUV')!;
    const suvModels = db.cars
      .filter((car) => car.categoryId === suv.id)
      .map((car) => db.models.find((model) => model.id === car.modelId)!.name);

    await userEvent.selectOptions(await screen.findByLabelText('Kategoria'), 'SUV');
    await userEvent.click(screen.getByRole('button', { name: 'Zastosuj filtry' }));

    await waitFor(() => expect(router.url).toContain(`kategoria=${suv.id}`));
    await waitFor(() => {
      const names = screen
        .getAllByRole('heading', { level: 3 })
        .map((heading) => heading.textContent);
      expect(names.length).toBeGreaterThan(0);
      expect(names.every((name) => suvModels.some((model) => name?.endsWith(model)))).toBe(true);
    });
  });

  it('offers to clear the filters when nothing matches', async () => {
    const { router } = await openApp(`/zarezerwuj?${period}&miejsca=9&paliwo=Electric`);

    const empty = await screen.findByRole('heading', {
      name: 'Brak dostępnych samochodów w tym terminie',
    });
    await userEvent.click(
      within(empty.parentElement!).getByRole('button', { name: 'Wyczyść filtry' }),
    );

    await waitFor(() => expect(router.url).not.toContain('paliwo'));
    expect(router.url).toContain('od=');
  });
});
