import { FormControl, FormGroup, Validators } from '@angular/forms';
import { ApiError } from '../http/api-error';
import { applyServerErrors, SERVER_ERROR_KEY } from './apply-server-errors';

function createForm() {
  return new FormGroup({
    email: new FormControl('taken@example.com', {
      nonNullable: true,
      validators: Validators.required,
    }),
    driver: new FormGroup({
      firstName: new FormControl('Jan', { nonNullable: true }),
    }),
  });
}

describe('applyServerErrors', () => {
  it('puts field codes on the matching controls, including nested ones', () => {
    const form = createForm();
    const error = new ApiError(400, 'Validation.Failed', null, {
      email: ['Identity.InvalidEmail', 'Identity.EmailTooLong'],
      'driver.firstName': ['Identity.FirstNameTooLong'],
    });

    const unmatched = applyServerErrors(form, error);

    expect(unmatched).toEqual([]);
    expect(form.controls.email.errors).toEqual({ [SERVER_ERROR_KEY]: 'Identity.InvalidEmail' });
    expect(form.controls.email.touched).toBe(true);
    expect(form.controls.driver.controls.firstName.errors).toEqual({
      [SERVER_ERROR_KEY]: 'Identity.FirstNameTooLong',
    });
  });

  it('returns the codes of fields the form does not have', () => {
    const form = createForm();
    const error = new ApiError(400, 'Validation.Failed', null, { page: ['Paging.InvalidPage'] });

    expect(applyServerErrors(form, error)).toEqual(['Paging.InvalidPage']);
  });

  it('returns the error code itself for problems other than validation', () => {
    const form = createForm();

    expect(applyServerErrors(form, new ApiError(409, 'Identity.EmailTaken'))).toEqual([
      'Identity.EmailTaken',
    ]);
    expect(form.controls.email.errors).toBeNull();
  });

  it('lets the server error disappear once the user edits the control', () => {
    const form = createForm();
    applyServerErrors(
      form,
      new ApiError(400, 'Validation.Failed', null, { email: ['Identity.InvalidEmail'] }),
    );

    form.controls.email.setValue('new@example.com');

    expect(form.controls.email.errors).toBeNull();
  });
});
