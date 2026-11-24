import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { Checkbox } from '@shared/ui/checkbox/checkbox';
import { KeyValue } from '@shared/ui/content/content';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { LevelSlider } from '@shared/ui/slider/level-slider';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { ToastService } from '@shared/ui/toast/toast';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { StaffReservationsStore } from '../data-access/staff-reservations-store';

export type HandoverKind = 'issue' | 'return';

/**
 * Issue (Figma "Pracownik 04", RB-09, RB-26) and return (Figma "Pracownik 05", RB-10, RB-30) of a car: mileage, fuel
 * or battery level, a note, "wymaga serwisu" on return, and a warning about an unpaid balance. The return also ends a
 * reservation with a balance, which stays visible. Opened in a wrong status, the page goes back to the details.
 */
@Component({
  selector: 'app-handover-page',
  imports: [
    Alert,
    BusinessDatePipe,
    Button,
    Checkbox,
    CurrencyPipe,
    DecimalPipe,
    EmptyState,
    ErrorState,
    FieldControl,
    FormField,
    KeyValue,
    LevelSlider,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    Skeleton,
    TranslocoPipe,
  ],
  providers: [StaffReservationsStore],
  templateUrl: './handover-page.html',
  styleUrl: './panel-page.scss',
})
export class HandoverPage {
  /** Route parameter `:id`. */
  readonly id = input(undefined, { transform: numberAttribute });
  /** Route data: issue or return. */
  readonly kind = input<HandoverKind>('issue');

  private readonly store = inject(StaffReservationsStore);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);

  protected readonly paths = PanelPaths;
  protected readonly reservation = this.store.details(this.id);
  protected readonly fuelType = this.store.carFuelType(
    computed(() => this.reservation.value()?.car.id),
  );
  protected readonly energyLabel = computed(() =>
    this.fuelType.value() === 'Electric' ? 'staff.handover.battery' : 'staff.handover.fuel',
  );
  protected readonly text = (key: string) => `staff.handover.${this.kind()}.${key}`;

  protected readonly form = inject(NonNullableFormBuilder).group({
    mileage: [0, [Validators.required, Validators.min(0)]],
    energyLevel: [100, [Validators.required, Validators.min(0), Validators.max(100)]],
    note: ['', Validators.maxLength(1000)],
    requiresService: [false],
  });
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  /** The car is still out with another customer: the way out is replacing the car (RB-26). */
  protected readonly carStillRented = signal(false);

  constructor() {
    effect(() => {
      const details = this.reservation.value();
      if (!details) {
        return;
      }
      if (!details.actions.includes(this.kind())) {
        void this.router.navigate([PanelPaths.reservations, details.id], {
          state: {
            message: this.transloco.translate(`staff.handover.${this.kind()}.wrongStatus`),
          },
        });
        return;
      }
      if (this.form.pristine) {
        this.form.controls.mileage.setValue(details.car.mileage);
      }
    });
  }

  protected async submit(): Promise<void> {
    const id = this.id();
    this.form.markAllAsTouched();
    if (id === undefined || this.form.invalid || this.saving()) {
      return;
    }
    const value = this.form.getRawValue();
    const input = {
      mileage: Number(value.mileage),
      energyLevel: value.energyLevel,
      note: value.note.trim() || null,
    };
    this.saving.set(true);
    this.error.set(null);
    this.carStillRented.set(false);
    const result = await runAction(
      () =>
        this.kind() === 'issue'
          ? this.store.issue(id, input)
          : this.store.return(id, { ...input, requiresService: value.requiresService }),
      this.messages,
      this.form,
    );
    this.saving.set(false);
    if (result.ok) {
      this.toast.success(this.transloco.translate(this.text('done')));
      await this.router.navigate([PanelPaths.reservations, id]);
      return;
    }
    this.error.set(result.message);
    this.carStillRented.set(result.error?.code === 'Reservations.CarStillRented');
    if (result.error?.status === 409) {
      this.reservation.reload();
    }
  }
}
