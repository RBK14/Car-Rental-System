import { AbstractControl } from '@angular/forms';
import { ApiError } from '../http/api-error';

/** Validation error key under which {@link applyServerErrors} stores the backend error code of a control. */
export const SERVER_ERROR_KEY = 'server';

/**
 * Puts the field error codes of a backend validation problem on the matching form controls, so they render like
 * client-side validation errors (`control.errors.server` holds the code; use `errorMessage` for the text). The error
 * disappears when the user edits the control, because validators run again.
 *
 * Fields are matched by the backend's JSON path (`email`, `driver.firstName`), which works as long as the form
 * mirrors the request body.
 *
 * @returns Codes of fields without a matching control (or of the whole request), to show above the form.
 */
export function applyServerErrors(form: AbstractControl, error: ApiError): readonly string[] {
  if (!error.isValidation) {
    return [error.code];
  }

  const unmatched: string[] = [];

  for (const [field, codes] of Object.entries(error.fieldCodes)) {
    const code = codes[0];
    if (code === undefined) {
      continue;
    }

    const control = form.get(field);
    if (control) {
      control.setErrors({ ...control.errors, [SERVER_ERROR_KEY]: code });
      control.markAsTouched();
    } else {
      unmatched.push(code);
    }
  }

  return unmatched;
}
