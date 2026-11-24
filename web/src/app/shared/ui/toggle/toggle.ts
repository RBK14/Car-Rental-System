import { Component, forwardRef, signal } from '@angular/core';
import { NG_VALUE_ACCESSOR, type ControlValueAccessor } from '@angular/forms';

let nextId = 0;

/** On/off switch with a label ("Toggle" in Figma): a button with `role="switch"`, for Reactive Forms. */
@Component({
  selector: 'app-toggle',
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => Toggle), multi: true }],
  template: `
    <button
      type="button"
      role="switch"
      class="toggle__track"
      [attr.aria-checked]="on()"
      [id]="buttonId"
      [disabled]="isDisabled()"
      (click)="flip()"
      (blur)="onTouched()"
    >
      <span class="toggle__knob"></span>
    </button>
    <label class="toggle__label" [for]="buttonId"><ng-content /></label>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-10);
    }

    .toggle__track {
      position: relative;
      flex-shrink: 0;
      width: 40px;
      height: 24px;
      padding: 0;
      border: 0;
      border-radius: var(--radius-full);
      background: var(--color-bg-muted);
      transition: background-color var(--duration-normal) var(--easing-standard);
    }

    .toggle__track[aria-checked='true'] {
      background: var(--color-bg-brand);
    }

    .toggle__knob {
      position: absolute;
      top: 2px;
      left: 2px;
      width: 20px;
      height: 20px;
      border-radius: var(--radius-full);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
      transition: transform var(--duration-normal) var(--easing-standard);
    }

    .toggle__track[aria-checked='true'] .toggle__knob {
      transform: translateX(16px);
    }

    .toggle__track:disabled {
      opacity: 0.55;
      cursor: not-allowed;
    }

    .toggle__label {
      font: var(--font-body-sm-medium);
      color: var(--color-text-primary);
      cursor: pointer;
    }
  `,
})
export class Toggle implements ControlValueAccessor {
  protected readonly buttonId = `toggle-${++nextId}`;
  protected readonly on = signal(false);
  protected readonly isDisabled = signal(false);

  private onChange: (value: boolean) => void = () => undefined;
  protected onTouched: () => void = () => undefined;

  protected flip(): void {
    if (this.isDisabled()) {
      return;
    }
    this.on.update((value) => !value);
    this.onChange(this.on());
    this.onTouched();
  }

  writeValue(value: unknown): void {
    this.on.set(value === true);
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
