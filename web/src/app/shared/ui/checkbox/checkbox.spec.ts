import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { Toggle } from '../toggle/toggle';
import { Checkbox } from './checkbox';

describe('Checkbox', () => {
  async function setup(control: FormControl<boolean>) {
    await render(`<app-checkbox [formControl]="control">Akceptuję regulamin</app-checkbox>`, {
      imports: [Checkbox, ReactiveFormsModule],
      componentProperties: { control },
    });
    return screen.getByRole('checkbox', { name: 'Akceptuję regulamin' });
  }

  it('shows the value of the form control and writes the user choice back', async () => {
    const control = new FormControl(true, { nonNullable: true });
    const checkbox = await setup(control);
    expect(checkbox).toBeChecked();

    await userEvent.click(screen.getByText('Akceptuję regulamin'));

    expect(control.value).toBe(false);
    expect(checkbox).not.toBeChecked();
  });

  it('marks the control as touched on blur and follows its disabled state', async () => {
    const control = new FormControl(false, { nonNullable: true });
    const checkbox = await setup(control);

    checkbox.focus();
    checkbox.blur();
    control.disable();
    await new Promise((resolve) => setTimeout(resolve));

    expect(control.touched).toBe(true);
    expect(checkbox).toBeDisabled();
  });
});

describe('Toggle', () => {
  it('is a switch that flips the value with the label and the keyboard', async () => {
    const control = new FormControl(false, { nonNullable: true });
    await render(`<app-toggle [formControl]="control">Dostępny do wynajmu</app-toggle>`, {
      imports: [Toggle, ReactiveFormsModule],
      componentProperties: { control },
    });
    const toggle = screen.getByRole('switch', { name: 'Dostępny do wynajmu' });
    expect(toggle).toHaveAttribute('aria-checked', 'false');

    await userEvent.click(screen.getByText('Dostępny do wynajmu'));
    expect(control.value).toBe(true);
    expect(toggle).toHaveAttribute('aria-checked', 'true');

    toggle.focus();
    await userEvent.keyboard(' ');
    expect(control.value).toBe(false);
  });
});
