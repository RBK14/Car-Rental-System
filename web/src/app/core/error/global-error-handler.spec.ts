import { TestBed } from '@angular/core/testing';
import { ApiError } from '@shared/util/http/api-error';
import { provideI18nTesting } from '@testing/i18n';
import { ErrorNotifier } from './error-notifier';
import { GlobalErrorHandler } from './global-error-handler';

describe('GlobalErrorHandler', () => {
  let handler: GlobalErrorHandler;
  const notify = vi.fn<(message: string) => void>();

  beforeEach(() => {
    notify.mockReset();
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    TestBed.configureTestingModule({
      providers: [
        provideI18nTesting(),
        GlobalErrorHandler,
        { provide: ErrorNotifier, useValue: { error: notify } },
      ],
    });
    handler = TestBed.inject(GlobalErrorHandler);
  });

  afterEach(() => vi.restoreAllMocks());

  it('logs unexpected errors and shows a generic message', () => {
    const error = new TypeError('x is undefined');

    handler.handleError(error);

    expect(console.error).toHaveBeenCalledWith(error);
    expect(notify).toHaveBeenCalledWith('Wystąpił nieoczekiwany błąd. Spróbuj ponownie później.');
  });

  it('shows the message of an API error nobody handled', () => {
    handler.handleError(new ApiError(409, 'Identity.EmailTaken'));

    expect(notify).toHaveBeenCalledWith('Konto z tym adresem e-mail już istnieje.');
  });

  it('does not notify again about errors the interceptor already handled', () => {
    handler.handleError(new ApiError(500, 'Http.Unexpected'));
    handler.handleError(new ApiError(401, 'Http.Unexpected'));

    expect(notify).not.toHaveBeenCalled();
  });
});
