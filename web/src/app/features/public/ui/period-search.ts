import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '@shared/ui/button/button';
import { Icon } from '@shared/ui/icon/icon';
import { SearchBar, SearchBarSeparator, SearchField } from '@shared/ui/search-bar/search-bar';
import {
  defaultRentalPeriod,
  rentalPeriodErrorKey,
  rentalPeriodValidator,
  type RentalPeriodValue,
} from '@shared/util/dates/rental-period';
import type { RentalMoments } from '../models/catalog';

/**
 * The search bar of the design: pickup and return date and time (business time, Europe/Warsaw) and the one rental
 * location (RB-12). Emits the period when it is valid (return after pickup, RB-02; pickup not in the past).
 */
@Component({
  selector: 'app-period-search',
  imports: [
    Button,
    Icon,
    ReactiveFormsModule,
    SearchBar,
    SearchBarSeparator,
    SearchField,
    TranslocoPipe,
  ],
  template: `
    <form
      [formGroup]="form"
      (ngSubmit)="submit()"
      [attr.aria-describedby]="errorKey() ? errorId : null"
    >
      <app-search-bar>
        <app-search-field
          #pickupDate
          icon="calendar"
          [label]="'public.search.pickupDate' | transloco"
        >
          <input
            class="search-field-input"
            type="date"
            formControlName="pickupDate"
            required
            [id]="pickupDate.controlId"
            [attr.aria-invalid]="invalid() || null"
          />
        </app-search-field>
        <app-search-field #pickupTime icon="clock" [label]="'public.search.pickupTime' | transloco">
          <input
            class="search-field-input"
            type="time"
            formControlName="pickupTime"
            required
            [id]="pickupTime.controlId"
            [attr.aria-invalid]="invalid() || null"
          />
        </app-search-field>
        <app-search-bar-separator />
        <app-search-field
          #returnDate
          icon="calendar"
          [label]="'public.search.returnDate' | transloco"
        >
          <input
            class="search-field-input"
            type="date"
            formControlName="returnDate"
            required
            [id]="returnDate.controlId"
            [attr.aria-invalid]="invalid() || null"
          />
        </app-search-field>
        <app-search-field #returnTime icon="clock" [label]="'public.search.returnTime' | transloco">
          <input
            class="search-field-input"
            type="time"
            formControlName="returnTime"
            required
            [id]="returnTime.controlId"
            [attr.aria-invalid]="invalid() || null"
          />
        </app-search-field>
        @if (showPlace()) {
          <app-search-bar-separator />
          <app-search-field icon="map-pin" [label]="'public.search.place' | transloco">
            {{ 'public.search.address' | transloco }}
          </app-search-field>
        }
        <button app-button size="lg" type="submit">
          <app-icon name="search" [size]="20" />
          {{ submitLabel() ?? ('public.search.submit' | transloco) }}
        </button>
      </app-search-bar>
    </form>
    @if (errorKey(); as key) {
      <p class="period-search__error" role="alert" [id]="errorId">{{ key | transloco }}</p>
    }
  `,
  styles: `
    :host {
      display: block;
    }

    .period-search__error {
      margin-top: var(--space-8);
      font: var(--font-body-sm-medium);
      color: var(--color-text-danger);
    }
  `,
})
export class PeriodSearch {
  /** Period to start with (from the URL). */
  readonly period = input<RentalMoments | null>(null);
  /** Error code of the backend for the period (e.g. `Catalog.InvalidDateRange`), shown under the bar. */
  readonly serverError = input<string | null>(null);
  readonly showPlace = input(true);
  readonly submitLabel = input<string | null>(null);
  readonly searched = output<RentalMoments>();

  protected readonly errorId = 'period-search-error';

  private readonly defaults = defaultRentalPeriod();

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      pickupDate: [this.defaults.pickupDate, Validators.required],
      pickupTime: [this.defaults.pickupTime, Validators.required],
      returnDate: [this.defaults.returnDate, Validators.required],
      returnTime: [this.defaults.returnTime, Validators.required],
    },
    { validators: rentalPeriodValidator() },
  );

  private readonly submitted = signal(false);
  private readonly status = toSignal(this.form.statusChanges, { initialValue: this.form.status });

  protected readonly invalid = computed(() => this.submitted() && this.status() === 'INVALID');

  protected readonly errorKey = computed(() => {
    this.status();
    if (!this.submitted()) {
      return this.serverError() ? `errors.${this.serverError()}` : null;
    }
    if (this.form.errors) {
      return rentalPeriodErrorKey(this.form.errors);
    }
    return this.status() === 'INVALID' ? 'ui.rentalPeriod.errors.required' : null;
  });

  constructor() {
    effect(() => {
      const period = this.period();
      if (period) {
        const value: RentalPeriodValue = {
          pickupDate: period.pickup.date,
          pickupTime: period.pickup.time,
          returnDate: period.return.date,
          returnTime: period.return.time,
        };
        this.form.setValue(value);
      }
    });
  }

  protected submit(): void {
    this.submitted.set(true);
    this.form.updateValueAndValidity();
    if (this.form.invalid) {
      return;
    }
    const value = this.form.getRawValue();
    this.searched.emit({
      pickup: { date: value.pickupDate, time: value.pickupTime },
      return: { date: value.returnDate, time: value.returnTime },
    });
  }
}
