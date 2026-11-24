import { Component, forwardRef, input, signal } from '@angular/core';
import { NG_VALUE_ACCESSOR, type ControlValueAccessor } from '@angular/forms';
import { Icon } from '../icon/icon';

let nextId = 0;

/** Checkbox with a label ("Checkbox" in Figma) on a native input, for Reactive Forms. */
@Component({
  selector: 'app-checkbox',
  imports: [Icon],
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => Checkbox), multi: true }],
  template: `
    <input
      type="checkbox"
      class="checkbox__input"
      [id]="inputId"
      [checked]="checked()"
      [disabled]="isDisabled()"
      [attr.aria-describedby]="describedBy()"
      [attr.aria-invalid]="invalid() || null"
      (change)="toggle($event)"
      (blur)="onTouched()"
    />
    <label class="checkbox__label" [for]="inputId">
      <span class="checkbox__box" aria-hidden="true">
        @if (checked()) {
          <app-icon name="check" [size]="14" />
        }
      </span>
      <span class="checkbox__text"><ng-content /></span>
    </label>
  `,
  styles: `
    :host {
      position: relative;
      display: inline-flex;
    }

    .checkbox__input {
      position: absolute;
      inset: 0;
      width: 20px;
      height: 20px;
      margin: 0;
      opacity: 0;
    }

    .checkbox__label {
      display: inline-flex;
      align-items: flex-start;
      gap: var(--space-10);
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
      cursor: pointer;
    }

    .checkbox__box {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      width: 20px;
      height: 20px;
      border: 1.5px solid var(--color-border-strong);
      border-radius: var(--radius-sm);
      background: var(--color-bg-surface);
      color: var(--color-icon-inverse);
    }

    .checkbox__input:checked + .checkbox__label .checkbox__box {
      border-color: var(--color-bg-brand);
      background: var(--color-bg-brand);
    }

    .checkbox__input:focus-visible + .checkbox__label .checkbox__box {
      outline: 2px solid var(--color-border-brand);
      outline-offset: 2px;
    }

    .checkbox__input[aria-invalid='true'] + .checkbox__label .checkbox__box {
      border-color: var(--color-border-danger);
    }

    .checkbox__input:disabled + .checkbox__label {
      opacity: 0.55;
      cursor: not-allowed;
    }
  `,
})
export class Checkbox implements ControlValueAccessor {
  /** Ids of elements describing the checkbox (e.g. an error message). */
  readonly describedBy = input<string | null>(null);
  readonly invalid = input(false);

  protected readonly inputId = `checkbox-${++nextId}`;
  protected readonly checked = signal(false);
  protected readonly isDisabled = signal(false);

  private onChange: (value: boolean) => void = () => undefined;
  protected onTouched: () => void = () => undefined;

  protected toggle(event: Event): void {
    const value = (event.target as HTMLInputElement).checked;
    this.checked.set(value);
    this.onChange(value);
  }

  writeValue(value: unknown): void {
    this.checked.set(value === true);
  }

  registerOnChange(fn: (value: boolean) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }
}
