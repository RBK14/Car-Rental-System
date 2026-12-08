import { booleanAttribute, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Badge } from '../badge/badge';
import { CarPhoto } from '../car-photo/car-photo';
import { Icon } from '../icon/icon';

/** Row of a cost summary ("Summary Row" in Figma); `total` for the sum. */
@Component({
  selector: 'app-summary-row',
  template: `
    <span class="summary-row__label">{{ label() }}</span>
    <span class="summary-row__value">{{ value() }}</span>
  `,
  host: { '[class]': '"summary-row summary-row--" + type()' },
  styles: `
    :host {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-12);
    }

    :host(.summary-row--default) {
      padding-block: var(--space-8);
      font: var(--font-body-sm);
    }

    :host(.summary-row--default) .summary-row__label {
      color: var(--color-text-secondary);
    }

    :host(.summary-row--default) .summary-row__value {
      font-weight: 600;
      color: var(--color-text-primary);
    }

    :host(.summary-row--total) {
      margin-top: var(--space-8);
      padding-top: var(--space-16);
      border-top: 1px solid var(--color-border-default);
      color: var(--color-text-primary);
    }

    :host(.summary-row--total) .summary-row__label {
      font: var(--font-body-md-semibold);
    }

    :host(.summary-row--total) .summary-row__value {
      font: var(--font-price-lg);
      letter-spacing: var(--tracking-price-lg);
    }
  `,
})
export class SummaryRow {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
  readonly type = input<'default' | 'total'>('default');
}

/**
 * Summary of a reservation ("Booking Summary" in Figma): car, period and place, cost rows (projected
 * `app-summary-row`) and the note that the category and transmission are guaranteed (RB-28).
 */
@Component({
  selector: 'app-booking-summary',
  imports: [Badge, CarPhoto, Icon, TranslocoPipe],
  template: `
    <h2 class="summary__heading">{{ heading() ?? ('ui.bookingSummary.heading' | transloco) }}</h2>
    <div class="summary__car">
      <app-car-photo class="summary__photo" size="sm" [src]="photoUrl()" [alt]="carName()" />
      <div class="summary__car-text">
        <p class="summary__car-name">{{ carName() }}</p>
        <app-badge tone="brand" [dot]="false">{{ category() }}</app-badge>
      </div>
    </div>
    <dl class="summary__term">
      <div class="summary__term-row">
        <dt>
          <app-icon class="summary__term-icon" name="calendar" [size]="18" />
          {{ 'ui.bookingSummary.pickup' | transloco }}
        </dt>
        <dd>{{ pickup() }}</dd>
      </div>
      <div class="summary__term-row">
        <dt>
          <app-icon class="summary__term-icon" name="calendar" [size]="18" />
          {{ 'ui.bookingSummary.return' | transloco }}
        </dt>
        <dd>{{ returnAt() }}</dd>
      </div>
      <div class="summary__term-row">
        <dt>
          <app-icon class="summary__term-icon" name="map-pin" [size]="18" />
          {{ 'ui.bookingSummary.place' | transloco }}
        </dt>
        <dd>{{ place() }}</dd>
      </div>
    </dl>
    <div class="summary__rows"><ng-content select="app-summary-row" /></div>
    @if (showGuarantee()) {
      <p class="summary__guarantee">
        <app-icon name="shield" [size]="16" />
        {{ 'ui.bookingSummary.guarantee' | transloco }}
      </p>
    }
    <ng-content />
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-20);
      padding: var(--space-24);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
    }

    .summary__heading {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
    }

    .summary__car {
      display: flex;
      align-items: center;
      gap: var(--space-14);
    }

    .summary__photo {
      flex-shrink: 0;
      width: 96px;
      height: 64px;
      border-radius: var(--radius-sm);
    }

    .summary__car-text {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--space-6);
    }

    .summary__car-name {
      font: var(--font-body-md-semibold);
    }

    .summary__term {
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      margin: 0;
      padding: var(--space-16);
      border-radius: var(--radius-md);
      background: var(--color-bg-canvas);
    }

    /* A <dl> allows only <div> groups of <dt> and <dd>, so the icon sits in the <dt>, pulled into the left gutter. */
    .summary__term-row {
      position: relative;
      padding-left: calc(18px + var(--space-12));
    }

    .summary__term-icon {
      position: absolute;
      top: 0;
      left: 0;
      color: var(--color-icon-brand);
    }

    .summary__term-row dt {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .summary__term-row dd {
      margin: var(--space-2) 0 0;
      font: var(--font-body-sm-semibold);
      color: var(--color-text-primary);
    }

    .summary__rows {
      display: flex;
      flex-direction: column;
    }

    .summary__guarantee {
      display: flex;
      align-items: flex-start;
      gap: var(--space-8);
      padding: var(--space-12);
      border-radius: var(--radius-md);
      background: var(--color-bg-brand-subtle);
      font: var(--font-caption-md);
      color: var(--color-text-brand);
    }
  `,
})
export class BookingSummary {
  readonly heading = input<string | null>(null);
  readonly carName = input.required<string>();
  readonly category = input.required<string>();
  readonly photoUrl = input<string | null>(null);
  /** Formatted pick-up, e.g. "pt, 20 lis 2026 · 10:00". */
  readonly pickup = input.required<string>();
  readonly returnAt = input.required<string>();
  readonly place = input.required<string>();
  readonly showGuarantee = input(true, { transform: booleanAttribute });
}
