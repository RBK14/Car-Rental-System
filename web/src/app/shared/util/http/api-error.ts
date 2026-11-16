import { HttpErrorResponse } from '@angular/common/http';

/** Error codes the frontend assigns itself, next to the codes the backend returns (e.g. `Identity.EmailTaken`). */
export const ClientErrorCodes = {
  /** The backend rejected the request body; field codes are in {@link ApiError.fieldCodes}. Set by the backend. */
  validationFailed: 'Validation.Failed',
  /** The request did not reach the backend (no connection, CORS, aborted). */
  network: 'Http.NetworkError',
  /** A response without a recognisable problem body (e.g. a proxy error page). */
  unexpected: 'Http.Unexpected',
} as const;

/**
 * Problem response of the backend (RFC 9457 ProblemDetails with the extensions of `ErrorOrResultExtensions`):
 * `code` is the code of the first error, and for validation problems `codes` and `errors` group the error codes and
 * descriptions by request field (camelCase JSON path, e.g. `driver.firstName`).
 */
export interface ProblemDetails {
  readonly type?: string;
  readonly title?: string;
  readonly status?: number;
  readonly detail?: string;
  readonly instance?: string;
  readonly code?: string;
  readonly codes?: Readonly<Record<string, readonly string[]>>;
  readonly errors?: Readonly<Record<string, readonly string[]>>;
  readonly traceId?: string;
}

/**
 * Failed API call, as rethrown by the error interceptor. Show users the message of {@link code}
 * (`errorMessage` from `@shared/util/errors`), not {@link detail}: the backend writes details in English for
 * developers.
 */
export class ApiError extends Error {
  override readonly name = 'ApiError';

  constructor(
    /** HTTP status; 0 when the request did not reach the backend. */
    readonly status: number,
    readonly code: string,
    readonly detail: string | null = null,
    /** Error codes per request field; only filled for validation problems. */
    readonly fieldCodes: Readonly<Record<string, readonly string[]>> = {},
  ) {
    super(`${status} ${code}`);
  }

  get isValidation(): boolean {
    return this.code === ClientErrorCodes.validationFailed;
  }

  static fromHttpError(response: HttpErrorResponse): ApiError {
    if (response.status === 0) {
      return new ApiError(0, ClientErrorCodes.network);
    }

    const problem = asProblemDetails(response.error);

    return new ApiError(
      response.status,
      problem?.code ?? ClientErrorCodes.unexpected,
      problem?.detail ?? null,
      problem?.codes ?? {},
    );
  }
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError;
}

function asProblemDetails(body: unknown): ProblemDetails | null {
  return typeof body === 'object' &&
    body !== null &&
    typeof (body as ProblemDetails).code === 'string'
    ? (body as ProblemDetails)
    : null;
}
