import { CurrencyPipe } from '@angular/common';
import { Component, computed, forwardRef, input, signal } from '@angular/core';
import { NG_VALUE_ACCESSOR, type ControlValueAccessor } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';

export interface Range {
  readonly min: number;
  readonly max: number;
}

/**
 * Price range with two handles ("Range Slider" in Figma), for Reactive Forms (`{ min, max }`). Two native range
 * inputs, so it works with the keyboard and screen readers. Values are shown in PLN.
 */
@Component({
  selector: 'app-range-slider',
  imports: [CurrencyPipe, TranslocoPipe],
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => RangeSlider), multi: true },
  ],
  template: `
    <div class="range" [style.--from]="fromPercent()" [style.--to]="toPercent()">
      <div class="range__rail"></div>
      <div class="range__fill"></div>
      <input
        type="range"
        class="range__input"
        [min]="min()"
        [max]="max()"
        [step]="step()"
        [value]="value().min"
        [disabled]="isDisabled()"
        [attr.aria-label]="label() + ': ' + ('ui.rangeSlider.from' | transloco)"
        [attr.aria-valuetext]="value().min | currency: 'PLN' : 'symbol' : '1.0-0'"
        (input)="changeMin($event)"
        (blur)="onTouched()"
      />
      <input
        type="range"
        class="range__input"
        [min]="min()"
        [max]="max()"
        [step]="step()"
        [value]="value().max"
        [disabled]="isDisabled()"
        [attr.aria-label]="label() + ': ' + ('ui.rangeSlider.to' | transloco)"
        [attr.aria-valuetext]="value().max | currency: 'PLN' : 'symbol' : '1.0-0'"
        (input)="changeMax($event)"
        (blur)="onTouched()"
      />
    </div>
    <div class="range__values" aria-hidden="true">
      <span>{{ value().min | currency: 'PLN' : 'symbol' : '1.0-0' }}</span>
      <span>{{ value().max | currency: 'PLN' : 'symbol' : '1.0-0' }}</span>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-10);
    }

    .range {
      position: relative;
      height: 20px;
    }

    .range__rail,
    .range__fill {
      position: absolute;
      top: 50%;
      height: 4px;
      border-radius: var(--radius-xs);
      transform: translateY(-50%);
    }

    .range__rail {
      left: 0;
      right: 0;
      background: var(--color-bg-muted);
    }

    .range__fill {
      left: calc(var(--from) * (100% - 20px) / 100 + 10px);
      right: calc((100 - var(--to)) * (100% - 20px) / 100 + 10px);
      background: var(--color-bg-brand);
    }

    .range__input {
      position: absolute;
      inset: 0;
      width: 100%;
      height: 20px;
      margin: 0;
      appearance: none;
      background: none;
      pointer-events: none;
    }

    .range__input::-webkit-slider-thumb {
      width: 20px;
      height: 20px;
      appearance: none;
      border: 3px solid var(--color-bg-brand);
      border-radius: var(--radius-full);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
      cursor: pointer;
      pointer-events: auto;
    }

    .range__input::-moz-range-thumb {
      width: 14px;
      height: 14px;
      border: 3px solid var(--color-bg-brand);
      border-radius: var(--radius-full);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
      cursor: pointer;
      pointer-events: auto;
    }

    .range__input:focus-visible::-webkit-slider-thumb {
      box-shadow: var(--shadow-focus-brand);
    }

    .range__input:focus-visible::-moz-range-thumb {
      box-shadow: var(--shadow-focus-brand);
    }

    .range__values {
      display: flex;
      justify-content: space-between;
      font: var(--font-caption-md);
      color: var(--color-text-secondary);
    }
  `,
})
export class RangeSlider implements ControlValueAccessor {
  /** Name of the range (e.g. "Cena za dobę"); each handle adds "od" or "do". */
  readonly label = input.required<string>();
  readonly min = input(0);
  readonly max = input(100);
  readonly step = input(1);

  protected readonly value = signal<Range>({ min: 0, max: 100 });
  protected readonly isDisabled = signal(false);

  protected readonly fromPercent = computed(() => this.percent(this.value().min));
  protected readonly toPercent = computed(() => this.percent(this.value().max));

  private onChange: (value: Range) => void = () => undefined;
  protected onTouched: () => void = () => undefined;

  protected changeMin(event: Event): void {
    const min = Math.min(Number((event.target as HTMLInputElement).value), this.value().max);
    (event.target as HTMLInputElement).value = String(min);
    this.emit({ min, max: this.value().max });
  }

  protected changeMax(event: Event): void {
    const max = Math.max(Number((event.target as HTMLInputElement).value), this.value().min);
    (event.target as HTMLInputElement).value = String(max);
    this.emit({ min: this.value().min, max });
  }

  writeValue(value: Range | null): void {
    this.value.set(value ?? { min: this.min(), max: this.max() });
  }

  registerOnChange(fn: (value: Range) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.isDisabled.set(isDisabled);
  }

  private emit(value: Range): void {
    this.value.set(value);
    this.onChange(value);
  }

  private percent(value: number): number {
    const span = this.max() - this.min();
    return span > 0 ? ((value - this.min()) / span) * 100 : 0;
  }
}
