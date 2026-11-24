import { Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Badge } from '@shared/ui/badge/badge';
import { Button } from '@shared/ui/button/button';
import { CarPhoto } from '@shared/ui/car-photo/car-photo';
import { KeyValue } from '@shared/ui/content/content';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { PaymentSummary } from '@shared/ui/reservation/payment-summary';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { ReservationStatus } from '@shared/ui/status/status';
import { ToastService } from '@shared/ui/toast/toast';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { MyReservationsStore } from '../data-access/my-reservations-store';
import type { MyReservation } from '../models/my-reservations';

/**
 * A reservation of the customer (Figma "05", "11", "13"): assigned car, term, payment and balance, with "Zapłać" or
 * "Dopłać saldo" and cancelling before the car is issued (Figma "12", RB-22, RB-23). Another customer's or a missing
 * reservation is just "not found" (WN-05). The history joins after CRS-112.
 */
@Component({
  selector: 'app-my-reservation-page',
  imports: [
    Alert,
    Badge,
    BusinessDatePipe,
    Button,
    CarPhoto,
    EmptyState,
    ErrorState,
    Icon,
    KeyValue,
    PageHeader,
    PaymentSummary,
    ReservationStatus,
    RouterLink,
    Skeleton,
    TranslocoPipe,
  ],
  providers: [MyReservationsStore],
  templateUrl: './my-reservation-page.html',
  styleUrl: './account-page.scss',
})
export class MyReservationPage {
  /** Route parameter `:id`. */
  readonly id = input(undefined, { transform: numberAttribute });

  private readonly store = inject(MyReservationsStore);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmDialog);

  /** Just created in the booking (navigation state): show the number and the way to the payment. */
  protected readonly created =
    inject(Router).currentNavigation()?.extras.state?.['created'] === true;

  protected readonly paths = AppPaths;
  protected readonly reservation = this.store.details(this.id);
  private readonly cars = this.store.cars(
    computed(() => {
      const value = this.reservation.value();
      return value ? [value] : undefined;
    }),
  );
  protected readonly car = computed(() => {
    const value = this.reservation.value();
    return value ? (this.cars.value()?.get(value.id) ?? null) : null;
  });
  /** First payment or a top-up after a penalty (RB-29): different texts, the same payment page. */
  protected readonly topUp = computed(() => {
    const value = this.reservation.value();
    return value !== undefined && value.status !== 'PendingPayment';
  });

  protected readonly cancelling = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async cancel(reservation: MyReservation): Promise<void> {
    const confirmed = await this.confirm.open({
      title: this.transloco.translate('account.cancel.title', { number: reservation.number }),
      message: this.transloco.translate('account.cancel.message'),
      confirmLabel: this.transloco.translate('account.cancel.confirm'),
      cancelLabel: this.transloco.translate('account.cancel.keep'),
      tone: 'danger',
    });
    if (!confirmed) {
      return;
    }
    this.cancelling.set(true);
    this.error.set(null);
    const result = await runAction(() => this.store.cancel(reservation.id), this.messages);
    this.cancelling.set(false);
    if (result.ok) {
      this.toast.success(this.transloco.translate('account.cancel.done'));
    } else {
      this.error.set(result.message);
    }
    this.reservation.reload();
  }
}
