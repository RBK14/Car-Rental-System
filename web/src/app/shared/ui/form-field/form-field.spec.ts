import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { provideI18nTesting } from '@testing/i18n';
import { SERVER_ERROR_KEY } from '@shared/util/forms/apply-server-errors';
import { FieldControl } from './field-control';
import { FormField } from './form-field';

describe('FormField', () => {
  async function setup(control: FormControl<string>, hint: string | null = null) {
    await render(
      `<app-form-field label="Adres e-mail" [hint]="hint">
        <input appInput type="email" [formControl]="control" />
      </app-form-field>`,
      {
        imports: [FieldControl, FormField, ReactiveFormsModule],
        componentProperties: { control, hint },
        providers: [provideI18nTesting()],
      },
    );
    return screen.getByLabelText('Adres e-mail');
  }

  it('labels the control and describes it with the hint', async () => {
    const input = await setup(new FormControl('', { nonNullable: true }), 'Wyślemy potwierdzenie.');

    expect(input).toHaveAccessibleDescription('Wyślemy potwierdzenie.');
    expect(input).not.toHaveAttribute('aria-invalid');
  });

  it('shows the validation error after the user leaves the field', async () => {
    const control = new FormControl('', { nonNullable: true, validators: [Validators.required] });
    const input = await setup(control);
    expect(screen.queryByText('To pole jest wymagane.')).not.toBeInTheDocument();

    await userEvent.click(input);
    await userEvent.tab();

    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(input).toHaveAccessibleDescription('To pole jest wymagane.');
  });

  it('shows the text of a server error code', async () => {
    const control = new FormControl('jan@example.com', { nonNullable: true });
    const input = await setup(control);

    control.setErrors({ [SERVER_ERROR_KEY]: 'Identity.EmailTaken' });
    control.markAsTouched();
    await new Promise((resolve) => setTimeout(resolve));

    expect(input).toHaveAccessibleDescription('Konto z tym adresem e-mail już istnieje.');
  });
});
