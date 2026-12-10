import { ApiError } from '@shared/util/http/api-error';
import { openApp } from '@testing/app-testing';
import { screen, waitFor } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';

describe('LoginPage', () => {
  async function fill(email: string, password: string) {
    await userEvent.type(await screen.findByLabelText('Adres e-mail'), email);
    await userEvent.type(screen.getByLabelText('Hasło'), password);
    await userEvent.click(screen.getByRole('button', { name: 'Zaloguj się' }));
  }

  it('validates the fields before calling the API', async () => {
    const { auth } = await openApp('/logowanie');

    await userEvent.click(await screen.findByRole('button', { name: 'Zaloguj się' }));

    expect(screen.getByLabelText('Adres e-mail')).toHaveAccessibleDescription(
      'To pole jest wymagane.',
    );
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('shows why the server refused', async () => {
    const { auth } = await openApp('/logowanie');
    auth.login.mockRejectedValueOnce(new ApiError(401, 'Identity.InvalidCredentials'));

    await fill('jan.kowalski@example.com', 'zle-haslo');

    expect(await screen.findByText('Nieprawidłowy adres e-mail lub hasło.')).toBeInTheDocument();
  });

  it('goes back to the chosen car after signing in', async () => {
    const returnUrl = '/samochody/6?od=2026-12-01T10:00&do=2026-12-03T10:00';
    const { auth, router } = await openApp(`/logowanie?returnUrl=${encodeURIComponent(returnUrl)}`);

    await fill('jan.kowalski@example.com', 'Haslo123!');

    expect(auth.login).toHaveBeenCalledWith({
      email: 'jan.kowalski@example.com',
      password: 'Haslo123!',
    });
    await waitFor(() => expect(router.url).toBe(returnUrl));
  });

  it('moves the focus to the main content of the next layout after signing in', async () => {
    const { router } = await openApp('/logowanie');

    await fill('jan.kowalski@example.com', 'Haslo123!');

    await waitFor(() => expect(router.url).toBe('/'));
    await waitFor(() => expect(document.getElementById('main-content')).toHaveFocus());
  });

  it('ignores a return address of another site', async () => {
    const { router } = await openApp(
      `/logowanie?returnUrl=${encodeURIComponent('//evil.example')}`,
    );

    await fill('jan.kowalski@example.com', 'Haslo123!');

    await waitFor(() => expect(router.url).toBe('/'));
  });
});

describe('RegisterPage', () => {
  async function fill(confirmPassword: string) {
    await userEvent.type(await screen.findByLabelText('Imię'), 'Jan');
    await userEvent.type(screen.getByLabelText('Nazwisko'), 'Nowy');
    await userEvent.type(screen.getByLabelText('Adres e-mail'), 'jan.nowy@example.com');
    await userEvent.type(screen.getByLabelText('Telefon'), '+48500100200');
    await userEvent.type(screen.getByLabelText('Hasło'), 'Haslo123!');
    await userEvent.type(screen.getByLabelText('Powtórz hasło'), confirmPassword);
  }

  it('requires the same password twice and the terms', async () => {
    const { auth } = await openApp('/rejestracja');
    await fill('Inne123!');

    await userEvent.click(screen.getByRole('button', { name: 'Załóż konto' }));

    expect(screen.getByText('Hasła się różnią.')).toBeInTheDocument();
    expect(screen.getByText('Zaakceptuj regulamin, żeby założyć konto.')).toBeInTheDocument();
    expect(auth.register).not.toHaveBeenCalled();
  });

  it('moves the focus to the first invalid field when the form is rejected', async () => {
    await openApp('/rejestracja');

    await userEvent.click(await screen.findByRole('button', { name: 'Załóż konto' }));

    await waitFor(() => expect(screen.getByLabelText('Imię')).toHaveFocus());
    expect(screen.getByLabelText('Imię')).toHaveAccessibleDescription('To pole jest wymagane.');
  });

  it('shows a taken e-mail at the field', async () => {
    const { auth } = await openApp('/rejestracja');
    auth.register.mockRejectedValueOnce(
      new ApiError(400, 'Validation.Failed', null, { email: ['Identity.EmailTaken'] }),
    );
    await fill('Haslo123!');
    await userEvent.click(screen.getByRole('checkbox'));

    await userEvent.click(screen.getByRole('button', { name: 'Załóż konto' }));

    await waitFor(() =>
      expect(screen.getByLabelText('Adres e-mail')).toHaveAttribute('aria-invalid', 'true'),
    );
    expect(auth.register).toHaveBeenCalledWith({
      firstName: 'Jan',
      lastName: 'Nowy',
      email: 'jan.nowy@example.com',
      phoneNumber: '+48500100200',
      password: 'Haslo123!',
    });
  });
});
