import { Dialog } from '@angular/cdk/dialog';
import { DecimalPipe } from '@angular/common';
import {
  Component,
  computed,
  effect,
  inject,
  Injector,
  input,
  numberAttribute,
  signal,
} from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { KeyValue } from '@shared/ui/content/content';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { PaymentSummary } from '@shared/ui/reservation/payment-summary';
import { ReservationHistory } from '@shared/ui/reservation/reservation-history';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { ReservationStatus } from '@shared/ui/status/status';
import { ToastService } from '@shared/ui/toast/toast';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import type { StaffReservationAction } from '@shared/util/reservations/reservation-actions';
import { firstValueFrom } from 'rxjs';
import { StaffReservationsStore } from '../data-access/staff-reservations-store';
import type { StaffReservationDetails } from '../models/reservations';
import { ExtendDialog, type ExtendData } from './extend-dialog';
import { ReplaceCarDialog, type ReplaceCarData } from './replace-car-dialog';

const DIALOG_OPTIONS = {
  panelClass: 'app-dialog-panel',
  backdropClass: 'app-dialog-backdrop',
  width: '640px',
  maxWidth: 'calc(100vw - 32px)',
} as const;

/** Operations confirmed in a dialog and sent at once (the others open a form or a dialog of their own). */
type QuickAction = Extract<StaffReservationAction, 'cancel' | 'markLate' | 'markNoShow'>;

/**
 * Reservation details for staff (Figma "Pracownik 03"): term, customer, car, payment and balance, history,
 * protocols and notes, with the actions of the status (decision: no `allowedActions`, the backend decides with 409).
 */
@Component({
  selector: 'app-reservation-details-page',
  imports: [
    Alert,
    BusinessDatePipe,
    Button,
    DecimalPipe,
    EmptyState,
    ErrorState,
    FieldControl,
    FormField,
    KeyValue,
    PageHeader,
    PaymentSummary,
    ReactiveFormsModule,
    ReservationHistory,
    ReservationStatus,
    RouterLink,
    Skeleton,
    TranslocoPipe,
  ],
  providers: [StaffReservationsStore],
  templateUrl: './reservation-details-page.html',
  styleUrl: './panel-page.scss',
})
export class ReservationDetailsPage {
  /** Route parameter `:id`. */
  readonly id = input(undefined, { transform: numberAttribute });
  /** Message carried from a form that refused the reservation's status (navigation state). */
  private readonly redirectMessage = inject(Router).currentNavigation()?.extras.state?.[
    'message'
  ] as string | undefined;

  private readonly store = inject(StaffReservationsStore);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmDialog);
  private readonly dialog = inject(Dialog);
  private readonly injector = inject(Injector);

  protected readonly paths = PanelPaths;
  protected readonly reservation = this.store.details(this.id);
  protected readonly notFound = computed(() => this.reservation.errorStatus() === 404);

  protected readonly busy = signal<StaffReservationAction | 'notes' | null>(null);
  protected readonly actionError = signal<string | null>(this.redirectMessage ?? null);

  protected readonly notes = new FormControl('', {
    nonNullable: true,
    validators: Validators.maxLength(1000),
  });

  constructor() {
    effect(() => {
      const value = this.reservation.value();
      if (value && !this.notes.dirty) {
        this.notes.setValue(value.notes ?? '');
      }
    });
  }

  protected has(details: StaffReservationDetails, action: StaffReservationAction): boolean {
    return details.actions.includes(action);
  }

  protected async run(details: StaffReservationDetails, action: QuickAction): Promise<void> {
    const confirmed = await this.confirm.open({
      title: this.transloco.translate(`staff.reservationDetails.confirm.${action}.title`, {
        number: details.number,
      }),
      message: this.transloco.translate(`staff.reservationDetails.confirm.${action}.message`),
      confirmLabel: this.transloco.translate(`staff.reservationDetails.actions.${action}`),
      tone: action === 'markLate' ? 'default' : 'danger',
    });
    if (!confirmed) {
      return;
    }
    const operations: Record<QuickAction, () => Promise<void>> = {
      cancel: () => this.store.cancel(details.id),
      markLate: () => this.store.markLate(details.id),
      markNoShow: () => this.store.markNoShow(details.id),
    };
    await this.act(action, operations[action], `staff.reservationDetails.toast.${action}`);
  }

  protected async replaceCar(details: StaffReservationDetails): Promise<void> {
    const ref = this.dialog.open<boolean, ReplaceCarData>(ReplaceCarDialog, {
      ...DIALOG_OPTIONS,
      data: { reservationId: details.id, number: details.number },
      ariaLabelledBy: 'replace-car-title',
      injector: this.injector,
    });
    await this.afterDialog(ref.closed, 'staff.reservationDetails.toast.replaceCar');
  }

  protected async extend(details: StaffReservationDetails): Promise<void> {
    const ref = this.dialog.open<boolean, ExtendData>(ExtendDialog, {
      ...DIALOG_OPTIONS,
      data: {
        reservationId: details.id,
        number: details.number,
        startAt: details.startAt,
        endAt: details.endAt,
        dailyRate: details.figures.dailyRate,
        totalPrice: details.figures.totalPrice,
        penaltyAmount: details.figures.penaltyAmount,
        balance: details.figures.balance,
      },
      ariaLabelledBy: 'extend-title',
      injector: this.injector,
    });
    await this.afterDialog(ref.closed, 'staff.reservationDetails.toast.extend');
  }

  protected async saveNotes(details: StaffReservationDetails): Promise<void> {
    if (this.notes.invalid) {
      return;
    }
    await this.act(
      'notes',
      () => this.store.updateNotes(details.id, this.notes.value),
      'staff.reservationDetails.toast.notes',
    );
    this.notes.markAsPristine();
  }

  private async afterDialog(
    closed: import('rxjs').Observable<boolean | undefined>,
    success: string,
  ): Promise<void> {
    if (await firstValueFrom(closed)) {
      this.toast.success(this.transloco.translate(success));
      this.reservation.reload();
    }
  }

  private async act(
    kind: StaffReservationAction | 'notes',
    operation: () => Promise<void>,
    success: string,
  ): Promise<void> {
    this.busy.set(kind);
    this.actionError.set(null);
    const result = await runAction(operation, this.messages);
    this.busy.set(null);
    if (result.ok) {
      this.toast.success(this.transloco.translate(success));
    } else {
      this.actionError.set(result.message);
    }
    // After a conflict (409) the status may have changed elsewhere: read it again either way.
    this.reservation.reload();
  }
}
