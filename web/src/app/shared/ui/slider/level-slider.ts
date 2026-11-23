import { Component, forwardRef, input, signal } from '@angular/core';
import { NG_VALUE_ACCESSOR, type ControlValueAccessor } from '@angular/forms';

let nextId = 0;

/**
 * Fuel or battery level 0–100% at issue and return ("Level Slider" in Figma; `handover_protocols.energy_level`), for
 * Reactive Forms. A native range input with a label and a scale.
 */
@Component({
  selector: 'app-level-slider',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => LevelSlider), multi: true },
  ],
  template: `
    <div class="level__top">
      <label class="level__label" [for]="inputId">{{ label() }}</label>
      <output class="level__value" [for]="inputId">{{ value() }}%</output>
    </div>
    <input
      type="range"
      class="level__input"
      min="0"
      max="100"
      [step]="step()"
      [id]="inputId"
      [value]="value()"
      [disabled]="isDisabled()"
      [attr.aria-valuetext]="value() + '%'"
      [style.--level.%]="value()"
      (input)="change($event)"
      (blur)="onTouched()"
    />
    <div class="level__scale" aria-hidden="true">
      <span>0%</span><span>25%</span><span>50%</span><span>75%</span><span>100%</span>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-10);
    }

    .level__top {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .level__label {
      font: var(--font-label-md);
      color: var(--color-text-primary);
    }

    .level__value {
      font: var(--font-body-sm-semibold);
      color: var(--color-text-brand);
    }

    .level__input {
      width: 100%;
      height: 20px;
      margin: 0;
      appearance: none;
      background: linear-gradient(
          to right,
          var(--color-bg-brand) 0 var(--level),
          var(--color-bg-muted) var(--level) 100%
        )
        center / 100% 6px no-repeat;
      border-radius: var(--radius-full);
      cursor: pointer;
    }

    .level__input::-webkit-slider-thumb {
      width: 20px;
      height: 20px;
      appearance: none;
      border: 3px solid var(--color-bg-brand);
      border-radius: var(--radius-full);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
    }

    .level__input::-moz-range-thumb {
      width: 14px;
      height: 14px;
      border: 3px solid var(--color-bg-brand);
      border-radius: var(--radius-full);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
    }

    .level__input:focus-visible {
      outline: none;
    }

    .level__input:focus-visible::-webkit-slider-thumb {
      box-shadow: var(--shadow-focus-brand);
    }

    .level__input:focus-visible::-moz-range-thumb {
      box-shadow: var(--shadow-focus-brand);
    }

    .level__scale {
      display: flex;
      justify-content: space-between;
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }
  `,
})
export class LevelSlider implements ControlValueAccessor {
  readonly label = input.required<string>();
  readonly step = input(5);

  protected readonly inputId = `level-${++nextId}`;
  protected readonly value = signal(100);
  protected readonly isDisabled = signal(false);

  private onChange: (value: number) => void = () => undefined;
  protected onTouched: () => void = () => undefined;

  protected change(event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    this.value.set(value);
    this.onChange(value);
  }

  writeValue(value: number | null): void {
    this.value.set(value ?? 0);
  }

  registerOnChange(fn: (value: number) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }
}
