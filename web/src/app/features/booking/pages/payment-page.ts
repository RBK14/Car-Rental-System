import { LiveAnnouncer } from '@angular/cdk/a11y';
import { CurrencyPipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  numberAttribute,
  signal,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { KeyValue } from '@shared/ui/content/content';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { ReservationStatus } from '@shared/ui/status/status';
import { Stepper } from '@shared/ui/stepper/stepper';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { BookingStore } from '../data-access/booking-store';
import type { BookingReservation } from '../models/booking';

/**
 * Test payment (Figma "06 Testowa karta płatności") and its confirmation ("07"). The amount is the balance from the
 * server: the first payment or a top-up after a penalty (RB-29). Only a "Zapłać" button, no card form and no time
 * limit (RB-21); the button is blocked until the answer, and paying again is safe (RB-20, WN-10).
 */
@Component({
  selector: 'app-payment-page',
  imports: [
    Alert,
    BusinessDatePipe,
    Button,
    CurrencyPipe,
    EmptyState,
    ErrorState,
    Icon,
    KeyValue,
    PageHeader,
    ReservationStatus,
    RouterLink,
    Skeleton,
    Stepper,
    TranslocoPipe,
  ],
  templateUrl: './payment-page.html',
  styleUrl: './booking-page.scss',
})
export class PaymentPage {
  /** Route parameter `:reservationId`. */
  readonly reservationId = input(undefined, { transform: numberAttribute });

  private readonly store = inject(BookingStore);
  private readonly messages = inject(ErrorMessages);
  private readonly transloco = inject(TranslocoService);
  private readonly announcer = inject(LiveAnnouncer);
  private readonly injector = inject(Injector);

  protected readonly paths = AppPaths;
  protected readonly reservation = this.store.reservation(this.reservationId);

  /** The reservation after paying; until then the one read from the server. */
  private readonly paid = signal<BookingReservation | null>(null);
  protected readonly current = computed(() => this.paid() ?? this.reservation.value() ?? null);
  /** Nothing due (also when the page is opened again after paying): the confirmation. */
  protected readonly settled = computed(() => {
    const value = this.current();
    return value !== null && value.balance <= 0;
  });

  protected readonly paying = signal(false);
  protected readonly error = signal<string | null>(null);

  private readonly confirmation = viewChild<ElementRef<HTMLElement>>('confirmation');

  protected async pay(): Promise<void> {
    const id = this.reservationId();
    if (id === undefined || this.paying()) {
      return;
    }
    this.paying.set(true);
    this.error.set(null);
    let result: BookingReservation | null = null;
    const outcome = await runAction(async () => {
      result = await this.store.pay(id);
    }, this.messages);
    this.paying.set(false);
    if (outcome.ok && result) {
      this.paid.set(result);
      // The view changes in place: move the focus to the confirmation and announce it (WCAG).
      afterNextRender(() => this.confirmation()?.nativeElement.focus(), {
        injector: this.injector,
      });
      void this.announcer.announce(this.transloco.translate('booking.payment.confirmed.title'));
    } else {
      this.error.set(outcome.message);
      this.reservation.reload();
    }
  }
}
