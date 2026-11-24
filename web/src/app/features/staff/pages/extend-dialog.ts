import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
  type AbstractControl,
  type ValidationErrors,
} from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { Alert } from '@shared/ui/alert/alert';
import { SummaryRow } from '@shared/ui/booking-summary/booking-summary';
import { Button } from '@shared/ui/button/button';
import { DialogBody, DialogFooter, DialogHeader } from '@shared/ui/dialog/dialog';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { fromBusinessIso, toBusinessIso } from '@shared/util/dates/rental-period';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { map } from 'rxjs';
import { StaffReservationsStore } from '../data-access/staff-reservations-store';

export interface ExtendData {
  readonly reservationId: number;
  readonly number: string;
  readonly startAt: string;
  readonly endAt: string;
  readonly dailyRate: number;
  readonly totalPrice: number;
  readonly penaltyAmount: number;
  readonly balance: number;
}

const DAY_MS = 24 * 60 * 60 * 1000;
const AMOUNT = /^\d+([.,]\d{1,2})?$/;

/** Penalty amount and reason come together or not at all (RB-31). */
function penaltyPair(group: AbstractControl): ValidationErrors | null {
  const amount = (group.get('penaltyAmount')?.value as string).trim();
  const reason = (group.get('penaltyReason')?.value as string).trim();
  return Boolean(amount) === Boolean(reason) ? null : { penaltyPair: true };
}

/**
 * Extending a late rental (RB-17, RB-31): a later return date in the future and an optional penalty with its reason.
 * The preview uses the rate saved in the reservation (RB-07) and is an estimate; the final price and balance come
 * from the API. Afterwards the reservation is "Samochód wydany" again.
 */
@Component({
  selector: 'app-extend-dialog',
  imports: [
    Alert,
    Button,
    CurrencyPipe,
    DialogBody,
    DialogFooter,
    DialogHeader,
    FieldControl,
    FormField,
    ReactiveFormsModule,
    SummaryRow,
    TranslocoPipe,
  ],
  template: `
    <app-dialog-header
      [title]="'staff.extend.title' | transloco: { number: data.number }"
      [subtitle]="'staff.extend.subtitle' | transloco"
      titleId="extend-title"
    />
    <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
      <app-dialog-body>
        @if (error(); as message) {
          <app-alert tone="danger">{{ message }}</app-alert>
        }
        <div class="row">
          <app-form-field [label]="'staff.extend.date' | transloco">
            <input appInput type="date" formControlName="date" />
          </app-form-field>
          <app-form-field [label]="'staff.extend.time' | transloco">
            <input appInput type="time" formControlName="time" />
          </app-form-field>
        </div>
        @if (laterError()) {
          <p class="error" role="alert">{{ 'staff.extend.errors.later' | transloco }}</p>
        }
        <div class="row">
          <app-form-field [label]="'staff.extend.penaltyAmount' | transloco">
            <input appInput inputmode="decimal" formControlName="penaltyAmount" />
          </app-form-field>
          <app-form-field [label]="'staff.extend.penaltyReason' | transloco">
            <input appInput formControlName="penaltyReason" />
          </app-form-field>
        </div>
        @if (pairError()) {
          <p class="error" role="alert">{{ 'staff.extend.errors.penaltyPair' | transloco }}</p>
        }
        @if (preview(); as estimate) {
          <div class="preview" role="status">
            <p class="preview__title">{{ 'staff.extend.preview' | transloco }}</p>
            <app-summary-row
              [label]="'staff.extend.days' | transloco"
              [value]="'× ' + estimate.days"
            />
            <app-summary-row
              [label]="'staff.extend.price' | transloco"
              [value]="(estimate.price | currency: 'PLN' : 'symbol' : '1.2-2') ?? ''"
            />
            <app-summary-row
              type="total"
              [label]="'staff.extend.balance' | transloco"
              [value]="(estimate.balance | currency: 'PLN' : 'symbol' : '1.2-2') ?? ''"
            />
          </div>
        }
      </app-dialog-body>
      <app-dialog-footer>
        <button app-button variant="secondary" type="button" (click)="ref.close(false)">
          {{ 'common.cancel' | transloco }}
        </button>
        <button app-button type="submit" [loading]="saving()">
          {{ 'staff.extend.submit' | transloco }}
        </button>
      </app-dialog-footer>
    </form>
  `,
  styles: `
    .row {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: var(--space-12);
    }

    app-dialog-body {
      display: flex;
      flex-direction: column;
      gap: var(--space-16);
    }

    .error {
      font: var(--font-body-sm-medium);
      color: var(--color-text-danger);
    }

    .preview {
      padding: var(--space-16);
      border-radius: var(--radius-md);
      background: var(--color-bg-subtle);
    }

    .preview__title {
      font: var(--font-body-sm-semibold);
    }
  `,
})
export class ExtendDialog {
  protected readonly data = inject<ExtendData>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  private readonly store = inject(StaffReservationsStore);
  private readonly messages = inject(ErrorMessages);

  private readonly current = fromBusinessIso(this.data.endAt);
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      date: [this.current.date, Validators.required],
      time: [this.current.time, Validators.required],
      penaltyAmount: ['', Validators.pattern(AMOUNT)],
      penaltyReason: ['', Validators.maxLength(500)],
    },
    { validators: penaltyPair },
  );
  private readonly value = toSignal(
    this.form.valueChanges.pipe(map(() => this.form.getRawValue())),
    {
      initialValue: this.form.getRawValue(),
    },
  );
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly submitted = signal(false);

  private readonly newEnd = computed(() => {
    const { date, time } = this.value();
    const iso = toBusinessIso({ date, time });
    return iso ? new Date(iso) : null;
  });
  /** Only later than the current return and in the future (RB-31); the backend checks it too. */
  protected readonly laterError = computed(() => {
    const end = this.newEnd();
    return this.submitted() && (!end || end <= new Date(this.data.endAt) || end <= new Date());
  });
  protected readonly pairError = computed(() => {
    this.value();
    return this.submitted() && this.form.hasError('penaltyPair');
  });

  /** Estimate of the new price and balance: saved rate × started days, plus the penalty (RB-06, RB-07, RB-29). */
  protected readonly preview = computed(() => {
    const end = this.newEnd();
    if (!end || end <= new Date(this.data.endAt)) {
      return null;
    }
    const days = Math.max(
      1,
      Math.ceil((end.getTime() - new Date(this.data.startAt).getTime()) / DAY_MS),
    );
    const price = days * this.data.dailyRate;
    const penalty = Number(this.value().penaltyAmount.replace(',', '.')) || 0;
    const paid = this.data.totalPrice + this.data.penaltyAmount - this.data.balance;
    return { days, price, balance: price + this.data.penaltyAmount + penalty - paid };
  });

  protected async submit(): Promise<void> {
    this.submitted.set(true);
    this.form.markAllAsTouched();
    const endAt = toBusinessIso({ date: this.value().date, time: this.value().time });
    if (this.form.invalid || this.laterError() || !endAt) {
      return;
    }
    const { penaltyAmount, penaltyReason } = this.form.getRawValue();
    this.saving.set(true);
    const result = await runAction(
      () =>
        this.store.extend(this.data.reservationId, {
          endAt,
          penaltyAmount: penaltyAmount.trim() ? Number(penaltyAmount.replace(',', '.')) : null,
          penaltyReason: penaltyReason.trim() || null,
        }),
      this.messages,
      this.form,
    );
    this.saving.set(false);
    if (result.ok) {
      this.ref.close(true);
    } else {
      this.error.set(result.message);
    }
  }
}
