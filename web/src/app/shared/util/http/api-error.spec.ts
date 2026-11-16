import { HttpErrorResponse } from '@angular/common/http';
import { ApiError, ClientErrorCodes, isApiError } from './api-error';

describe('ApiError.fromHttpError', () => {
  it('reads the code and detail of a problem response', () => {
    const error = ApiError.fromHttpError(
      new HttpErrorResponse({
        status: 409,
        error: {
          status: 409,
          code: 'Identity.EmailTaken',
          detail: 'An account with this e-mail exists.',
        },
      }),
    );

    expect(error.status).toBe(409);
    expect(error.code).toBe('Identity.EmailTaken');
    expect(error.detail).toBe('An account with this e-mail exists.');
    expect(error.isValidation).toBe(false);
  });

  it('reads the field codes of a validation problem', () => {
    const error = ApiError.fromHttpError(
      new HttpErrorResponse({
        status: 400,
        error: {
          code: 'Validation.Failed',
          codes: { email: ['Identity.InvalidEmail'] },
          errors: { email: ['E-mail address is not valid.'] },
        },
      }),
    );

    expect(error.isValidation).toBe(true);
    expect(error.fieldCodes).toEqual({ email: ['Identity.InvalidEmail'] });
  });

  it('marks requests that did not reach the backend as network errors', () => {
    const error = ApiError.fromHttpError(new HttpErrorResponse({ status: 0 }));

    expect(error.status).toBe(0);
    expect(error.code).toBe(ClientErrorCodes.network);
  });

  it('falls back to the unexpected code for responses without a problem body', () => {
    const error = ApiError.fromHttpError(
      new HttpErrorResponse({ status: 502, error: '<html>Bad Gateway</html>' }),
    );

    expect(error.status).toBe(502);
    expect(error.code).toBe(ClientErrorCodes.unexpected);
    expect(error.detail).toBeNull();
  });

  it('is recognised by isApiError', () => {
    expect(isApiError(new ApiError(404, 'Identity.UserNotFound'))).toBe(true);
    expect(isApiError(new Error('boom'))).toBe(false);
  });
});
