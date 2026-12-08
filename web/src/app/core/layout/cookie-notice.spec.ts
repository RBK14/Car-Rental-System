import { provideI18nTesting } from '@testing/i18n';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { COOKIE_NOTICE_STORAGE_KEY, COOKIE_NOTICE_VERSION, CookieNotice } from './cookie-notice';

describe('CookieNotice', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => vi.restoreAllMocks());

  async function setup() {
    return render(`<main id="main-content" tabindex="-1">Treść</main><app-cookie-notice />`, {
      imports: [CookieNotice],
      providers: [provideI18nTesting()],
    });
  }

  it('shows the notice on the first visit without taking the focus', async () => {
    await setup();

    const notice = screen.getByRole('region', { name: 'Pliki cookie' });
    expect(notice).toHaveAccessibleDescription(/wyłącznie niezbędnego pliku cookie/);
    expect(screen.getByRole('button', { name: 'Rozumiem' })).not.toHaveFocus();
  });

  it('closes after "Rozumiem", remembers it and moves the focus to the main content', async () => {
    await setup();

    await userEvent.click(screen.getByRole('button', { name: 'Rozumiem' }));

    expect(screen.queryByRole('region', { name: 'Pliki cookie' })).not.toBeInTheDocument();
    expect(localStorage.getItem(COOKIE_NOTICE_STORAGE_KEY)).toBe(COOKIE_NOTICE_VERSION);
    expect(screen.getByRole('main')).toHaveFocus();
  });

  it('closes with Escape from the keyboard', async () => {
    await setup();

    await userEvent.tab();
    expect(screen.getByRole('button', { name: 'Rozumiem' })).toHaveFocus();
    await userEvent.keyboard('{Escape}');

    expect(screen.queryByRole('region', { name: 'Pliki cookie' })).not.toBeInTheDocument();
    expect(localStorage.getItem(COOKIE_NOTICE_STORAGE_KEY)).toBe(COOKIE_NOTICE_VERSION);
  });

  it('stays hidden after a reload once acknowledged', async () => {
    localStorage.setItem(COOKIE_NOTICE_STORAGE_KEY, COOKIE_NOTICE_VERSION);
    await setup();

    expect(screen.queryByRole('region', { name: 'Pliki cookie' })).not.toBeInTheDocument();
  });

  it('shows again when the notice has a new version', async () => {
    localStorage.setItem(COOKIE_NOTICE_STORAGE_KEY, 'old');
    await setup();

    expect(screen.getByRole('region', { name: 'Pliki cookie' })).toBeInTheDocument();
  });

  it('still works when the browser blocks the storage', async () => {
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
      throw new DOMException('blocked', 'SecurityError');
    });
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('blocked', 'SecurityError');
    });
    await setup();

    await userEvent.click(screen.getByRole('button', { name: 'Rozumiem' }));

    expect(screen.queryByRole('region', { name: 'Pliki cookie' })).not.toBeInTheDocument();
  });
});
