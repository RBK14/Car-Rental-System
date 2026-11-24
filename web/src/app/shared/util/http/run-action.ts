import type { AbstractControl } from '@angular/forms';
import type { ErrorMessages } from '../errors/error-messages';
import { applyServerErrors } from '../forms/apply-server-errors';
import { isApiError, type ApiError } from './api-error';

export interface ActionResult {
  readonly ok: boolean;
  /** The failure of the API, for screens that react to a status (409: reload the data). */
  readonly error: ApiError | null;
  /** Text to show above the form or in a toast; null when the errors landed on the fields. */
  readonly message: string | null;
}

/**
 * Runs a mutation and turns an API failure into what a screen shows: field errors go onto the form
 * (`applyServerErrors`), the rest becomes the text of its code. Errors that are not API errors are rethrown for the
 * global error handler (web/AGENTS.md: do not swallow errors).
 */
export async function runAction(
  action: () => Promise<unknown>,
  messages: ErrorMessages,
  form?: AbstractControl,
): Promise<ActionResult> {
  try {
    await action();
    return { ok: true, error: null, message: null };
  } catch (error) {
    if (!isApiError(error)) {
      throw error;
    }
    const codes = form ? applyServerErrors(form, error) : [error.code];
    return { ok: false, error, message: codes.length ? messages.message(codes[0]) : null };
  }
}
