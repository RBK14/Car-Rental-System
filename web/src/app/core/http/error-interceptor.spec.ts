import { HttpClient, HttpContext, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { ApiError } from '@shared/util/http/api-error';
import { firstValueFrom } from 'rxjs';
import { AppPaths } from '../config/app-paths';
import { provideI18nTesting } from '@testing/i18n';
import { ErrorNotifier } from '../error/error-notifier';
import { errorInterceptor, REDIRECT_ON_UNAUTHORIZED } from './error-interceptor';

describe('errorInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let router: Router;
  const notify = vi.fn<(message: string) => void>();

  beforeEach(() => {
    notify.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideI18nTesting(),
        provideHttpClient(withInterceptors([errorInterceptor])),
        provideHttpClientTesting(),
        { provide: ErrorNotifier, useValue: { error: notify } },
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    backend.verify();
    vi.restoreAllMocks();
  });

  function request(url: string, context?: HttpContext): Promise<unknown> {
    return firstValueFrom(http.get(url, { context })).catch((error: unknown) => error);
  }

  async function failWith(status: number, body: object | null = null, context?: HttpContext) {
    const result = request('/api/test', context);
    backend.expectOne('/api/test').flush(body, { status, statusText: 'Error' });
    return result;
  }

  it('rethrows problems as ApiError for the caller to handle', async () => {
    const error = await failWith(409, { code: 'Identity.EmailTaken', detail: 'Taken.' });

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).code).toBe('Identity.EmailTaken');
    expect(notify).not.toHaveBeenCalled();
  });

  it('redirects to the sign-in page with the current URL on 401', async () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const error = await failWith(401);

    expect(error).toBeInstanceOf(ApiError);
    expect(navigate).toHaveBeenCalledWith([AppPaths.login], { queryParams: { returnUrl: '/' } });
  });

  it('does not redirect on 401 when the request opts out', async () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    await failWith(401, null, new HttpContext().set(REDIRECT_ON_UNAUTHORIZED, false));

    expect(navigate).not.toHaveBeenCalled();
  });

  it('navigates to the forbidden page on 403', async () => {
    const navigateByUrl = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    await failWith(403);

    expect(navigateByUrl).toHaveBeenCalledWith(AppPaths.forbidden);
  });

  it('notifies about server errors', async () => {
    await failWith(500, { code: 'Unexpected', detail: 'Boom.' });

    expect(notify).toHaveBeenCalledWith('Wystąpił nieoczekiwany błąd. Spróbuj ponownie później.');
  });

  it('notifies about requests that did not reach the backend', async () => {
    const result = request('/api/test');
    backend.expectOne('/api/test').error(new ProgressEvent('error'));

    const error = await result;

    expect((error as ApiError).status).toBe(0);
    expect(notify).toHaveBeenCalledWith(
      'Brak połączenia z serwerem. Sprawdź połączenie i spróbuj ponownie.',
    );
  });

  it('passes errors of non-API requests through unchanged', async () => {
    const result = request('/icons.svg');
    backend.expectOne('/icons.svg').flush(null, { status: 404, statusText: 'Not Found' });

    const error = await result;

    expect(error).not.toBeInstanceOf(ApiError);
    expect(notify).not.toHaveBeenCalled();
  });
});
