import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { Badge } from '../badge/badge';
import { SummaryRow } from '../booking-summary/booking-summary';

/** Amounts of a reservation as the backend computed them (the frontend only shows them, RB-06). */
export interface PaymentFigures {
  readonly dailyRate: number;
  readonly days: number;
  readonly totalPrice: number;
  readonly penaltyAmount: number;
  readonly penaltyReason: string | null;
  /** Total price plus penalty minus payments (RB-29, RB-30). */
  readonly balance: number;
  /** Payments, when the API gives them (staff); the customer sees the paid sum through the balance. */
  readonly payments:
    readonly { readonly id: number; readonly amount: number; readonly paidAt: string }[] | null;
}

/**
 * Payment and balance of a reservation: rate, started days, price, penalty with its reason, payments and the balance,
 * marked when something is due.
 */
@Component({
  selector: 'app-payment-summary',
  imports: [Badge, BusinessDatePipe, SummaryRow, TranslocoPipe],
  template: `
    <app-summary-row
      [label]="'ui.paymentSummary.rate' | transloco"
      [value]="money(figures().dailyRate)"
    />
    <app-summary-row
      [label]="'ui.paymentSummary.days' | transloco"
      [value]="'ui.paymentSummary.daysValue' | transloco: { count: figures().days }"
    />
    <app-summary-row
      [label]="'ui.paymentSummary.price' | transloco"
      [value]="money(figures().totalPrice)"
    />
    @if (figures().penaltyAmount > 0) {
      <app-summary-row
        [label]="
          figures().penaltyReason
            ? ('ui.paymentSummary.penaltyWithReason'
              | transloco: { reason: figures().penaltyReason })
            : ('ui.paymentSummary.penalty' | transloco)
        "
        [value]="money(figures().penaltyAmount)"
      />
    }
    @for (payment of figures().payments ?? []; track payment.id) {
      <app-summary-row
        [label]="
          'ui.paymentSummary.payment'
            | transloco: { date: (payment.paidAt | businessDate: 'd MMM y, HH:mm') }
        "
        [value]="'− ' + money(payment.amount)"
      />
    }
    <app-summary-row
      type="total"
      [label]="'ui.paymentSummary.balance' | transloco"
      [value]="money(figures().balance)"
    />
    <p class="payment__state">
      @if (due()) {
        <app-badge tone="warning">{{ 'ui.paymentSummary.due' | transloco }}</app-badge>
      } @else {
        <app-badge tone="success">{{ 'ui.paymentSummary.settled' | transloco }}</app-badge>
      }
    </p>
  `,
  providers: [CurrencyPipe],
  styles: `
    :host {
      display: flex;
      flex-direction: column;
    }

    .payment__state {
      margin-top: var(--space-12);
    }
  `,
})
export class PaymentSummary {
  readonly figures = input.required<PaymentFigures>();

  protected readonly due = computed(() => this.figures().balance > 0);

  private readonly currency = inject(CurrencyPipe);

  protected money(amount: number): string {
    return this.currency.transform(amount, 'PLN', 'symbol', '1.2-2') ?? '';
  }
}
