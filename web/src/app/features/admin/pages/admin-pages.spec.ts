import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { mockDb } from '@mocks/db/mock-db';
import { openApp } from '@testing/app-testing';
import { screen, waitFor, within } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

function openAsAdmin(url: string, confirm = true) {
  const dialog = { open: vi.fn(async () => confirm) };
  return openApp(url, {
    roles: ['Admin'],
    providers: [{ provide: ConfirmDialog, useValue: dialog }],
  }).then((app) => ({ ...app, dialog }));
}

describe('UsersPage', () => {
  it('filters the accounts by role through the URL', async () => {
    const { router } = await openAsAdmin('/panel/admin/uzytkownicy');
    expect(await screen.findByText('jan.kowalski@example.com')).toBeInTheDocument();

    await userEvent.click(screen.getByRole('tab', { name: /Pracownicy/ }));

    await waitFor(() => expect(router.url).toBe('/panel/admin/uzytkownicy?rola=Staff'));
    expect(await screen.findByText('pracownik@carrental.local')).toBeInTheDocument();
    expect(screen.queryByText('jan.kowalski@example.com')).not.toBeInTheDocument();
  });

  it('creates an employee account and reports a taken e-mail', async () => {
    await openAsAdmin('/panel/admin/uzytkownicy');
    const form = (await screen.findByRole('heading', { name: 'Nowe konto pracownika' }))
      .parentElement!;
    const field = (label: string) => within(form).getByLabelText(label);

    await userEvent.type(field('Imię'), 'Ola');
    await userEvent.type(field('Nazwisko'), 'Nowa');
    await userEvent.type(field('Adres e-mail'), 'jan.kowalski@example.com');
    await userEvent.type(field('Hasło początkowe'), 'Haslo123!');
    await userEvent.click(within(form).getByRole('button', { name: 'Utwórz konto' }));

    expect(
      await within(form).findByText('Konto z tym adresem e-mail już istnieje.'),
    ).toBeInTheDocument();

    await userEvent.clear(field('Adres e-mail'));
    await userEvent.type(field('Adres e-mail'), 'ola.nowa@carrental.local');
    await userEvent.click(within(form).getByRole('button', { name: 'Utwórz konto' }));

    await waitFor(() =>
      expect(mockDb().users.some((user) => user.email === 'ola.nowa@carrental.local')).toBe(true),
    );
    expect(mockDb().users.find((user) => user.email === 'ola.nowa@carrental.local')?.roles).toEqual(
      ['Staff'],
    );
  });

  it('locks an account only after confirmation', async () => {
    const { dialog } = await openAsAdmin('/panel/admin/uzytkownicy', false);

    await userEvent.click(await screen.findByRole('button', { name: 'Zablokuj konto Anna Nowak' }));
    expect(dialog.open).toHaveBeenCalled();
    expect(mockDb().users.find((user) => user.id === 1002)?.isLocked).toBe(false);

    dialog.open.mockResolvedValueOnce(true);
    await userEvent.click(screen.getByRole('button', { name: 'Zablokuj konto Anna Nowak' }));

    await waitFor(() =>
      expect(mockDb().users.find((user) => user.id === 1002)?.isLocked).toBe(true),
    );
  });
});

describe('CategoriesPage', () => {
  it('changes a rate with the notice that it applies to new reservations', async () => {
    await openAsAdmin('/panel/admin/kategorie');
    await userEvent.click(await screen.findByRole('button', { name: 'Edytuj kategorię SUV' }));

    expect(screen.getByText(/dotyczy tylko nowych rezerwacji/)).toBeInTheDocument();
    const rate = screen.getByLabelText('Stawka dobowa (zł)');
    await userEvent.clear(rate);
    await userEvent.type(rate, '12,345');
    await userEvent.click(screen.getByRole('button', { name: 'Zmień stawkę' }));
    expect(rate).toHaveAttribute('aria-invalid', 'true');

    await userEvent.clear(rate);
    await userEvent.type(rate, '299,50');
    await userEvent.click(screen.getByRole('button', { name: 'Zmień stawkę' }));

    await waitFor(() =>
      expect(mockDb().categories.find((category) => category.name === 'SUV')?.dailyRate).toBe(
        299.5,
      ),
    );
  });

  it('explains why a category with cars cannot be deleted', async () => {
    await openAsAdmin('/panel/admin/kategorie');

    await userEvent.click(await screen.findByRole('button', { name: 'Usuń kategorię SUV' }));

    expect(
      await screen.findByText('Nie można usunąć kategorii, do której są przypisane samochody.'),
    ).toBeInTheDocument();
  });

  it('shows the price the backend computes for a period', async () => {
    await openAsAdmin('/panel/admin/kategorie');
    await screen.findByRole('button', { name: 'Edytuj kategorię SUV' });
    const suv = mockDb().categories.find((category) => category.name === 'SUV')!;
    const inDays = (days: number) =>
      new Date(Date.now() + days * 86_400_000).toISOString().slice(0, 10);

    await userEvent.selectOptions(screen.getByLabelText('Kategoria'), String(suv.id));
    await userEvent.type(screen.getByLabelText('Data odbioru'), inDays(10));
    await userEvent.type(screen.getByLabelText('Data zwrotu'), inDays(13));

    const result = await screen.findByRole('status');
    await waitFor(() => expect(within(result).getByText('× 3')).toBeInTheDocument());
  });
});

describe('DictionariesPage', () => {
  it('adds a make and reports a duplicate name', async () => {
    await openAsAdmin('/panel/admin/slowniki');
    const name = await screen.findByLabelText('Nowa marka');

    await userEvent.type(name, 'Toyota');
    await userEvent.click(screen.getAllByRole('button', { name: 'Dodaj' })[0]!);
    expect(await screen.findByText('Marka o tej nazwie już istnieje.')).toBeInTheDocument();

    await userEvent.clear(name);
    await userEvent.type(name, 'Mazda');
    await userEvent.click(screen.getAllByRole('button', { name: 'Dodaj' })[0]!);
    expect(await screen.findByRole('button', { name: 'Mazda' })).toBeInTheDocument();
  });

  it('shows the models of the chosen make and refuses to delete one in use', async () => {
    await openAsAdmin('/panel/admin/slowniki');
    expect(await screen.findByText('Wybierz markę z listy obok.')).toBeInTheDocument();

    await userEvent.click(await screen.findByRole('button', { name: 'Toyota' }));
    await userEvent.click(await screen.findByRole('button', { name: 'Usuń: Corolla' }));

    expect(
      await screen.findByText('Nie można usunąć pozycji, która jest używana.'),
    ).toBeInTheDocument();
  });
});
