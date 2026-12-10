import { CurrencyPipe } from '@angular/common';
import {
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  LOCALE_ID,
  numberAttribute,
  signal,
} from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthStore } from '@core/auth/auth-store';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { BookingSummary, SummaryRow } from '@shared/ui/booking-summary/booking-summary';
import { Button } from '@shared/ui/button/button';
import { Checkbox } from '@shared/ui/checkbox/checkbox';
import { KeyValue } from '@shared/ui/content/content';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { Stepper } from '@shared/ui/stepper/stepper';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import {
  parseUrlMoment,
  toBusinessIso,
  type LocalMoment,
  type RentalPeriod,
} from '@shared/util/dates/rental-period';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { focusFirstInvalid } from '@shared/util/forms/focus-first-invalid';
import { runAction } from '@shared/util/http/run-action';
import { BookingStore } from '../data-access/booking-store';

/** Codes after which the car cannot be booked in the period: back to the search with the same period. */
const TAKEN = [
  'Reservations.Overlap',
  'Reservations.CarUnavailable',
  'Reservations.CarStillRented',
];

/**
 * Booking summary (Figma "04 Podsumowanie rezerwacji"): the car, the period and the price from the backend, the
 * customer's data from the account (Notion: "dane kierowcy" means confirming them) and the terms. After creating the
 * reservation the customer goes to its details with the number and "Przejdź do płatności".
 */
@Component({
  selector: 'app-booking-summary-page',
  imports: [
    Alert,
    BookingSummary,
    Button,
    Checkbox,
    CurrencyPipe,
    EmptyState,
    ErrorState,
    Icon,
    KeyValue,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    Skeleton,
    Stepper,
    SummaryRow,
    TranslocoPipe,
  ],
  templateUrl: './booking-summary-page.html',
  styleUrl: './booking-page.scss',
})
export class BookingSummaryPage {
  /** Route parameter `:carId`. */
  readonly carId = input(undefined, { transform: numberAttribute });
  /** Query params of the period, as the catalogue writes them (`2026-11-20T10:00`). */
  readonly od = input<string | null>(null);
  readonly do = input<string | null>(null);

  private readonly store = inject(BookingStore);
  private readonly router = inject(Router);
  private readonly messages = inject(ErrorMessages);
  private readonly locale = inject(LOCALE_ID);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);
  protected readonly user = inject(AuthStore).user;
  protected readonly paths = AppPaths;

  private readonly pickup = computed(() => parseUrlMoment(this.od()));
  private readonly return = computed(() => parseUrlMoment(this.do()));
  protected readonly period = computed<RentalPeriod | null>(() => {
    const pickup = this.pickup();
    const ret = this.return();
    return pickup && ret ? { from: toBusinessIso(pickup)!, to: toBusinessIso(ret)! } : null;
  });
  protected readonly periodParams = computed(() => ({ od: this.od(), do: this.do() }));
  protected readonly car = this.store.car(this.carId, this.period);

  /** Back here after correcting the account data. */
  protected readonly accountParams = computed(() => ({ returnUrl: this.router.url }));

  protected readonly terms = new FormControl(false, {
    nonNullable: true,
    validators: Validators.requiredTrue,
  });
  protected readonly termsError = signal(false);
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly taken = signal(false);

  constructor() {
    // Without a car or a period there is nothing to book: back to the search.
    effect(() => {
      if (this.carId() === undefined || !this.period()) {
        void this.router.navigate([AppPaths.book], { replaceUrl: true });
      }
    });
  }

  protected format(moment: LocalMoment | null): string {
    return moment
      ? formatBusinessDate(toBusinessIso(moment)!, 'EEE, d MMM y · HH:mm', this.locale)
      : '';
  }

  protected readonly pickupText = computed(() => this.format(this.pickup()));
  protected readonly returnText = computed(() => this.format(this.return()));

  protected async confirm(): Promise<void> {
    const carId = this.carId();
    const period = this.period();
    this.termsError.set(!this.terms.value);
    if (!this.terms.value) {
      focusFirstInvalid(this.host, this.injector);
      return;
    }
    if (carId === undefined || !period || this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    this.taken.set(false);
    let id: number | null = null;
    const result = await runAction(async () => {
      id = await this.store.create(carId, period);
    }, this.messages);
    this.submitting.set(false);
    if (result.ok && id !== null) {
      await this.router.navigate([AppPaths.myReservations, id], { state: { created: true } });
      return;
    }
    this.error.set(result.message);
    this.taken.set(TAKEN.includes(result.error?.code ?? ''));
  }
}
