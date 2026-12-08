import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Badge } from '../badge/badge';
import { Button } from '../button/button';
import { CarPhoto } from '../car-photo/car-photo';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';
import { SpecItem } from '../spec-item/spec-item';

export interface CarSpec {
  readonly icon: IconName;
  readonly label: string;
}

/**
 * Car in the search results ("Car Card" in Figma): photo, name, category, specs, daily rate and "Szczegóły". The
 * page passes the texts of the specs (e.g. "5 miejsc", "Automat").
 */
@Component({
  selector: 'app-car-card',
  imports: [Badge, Button, CarPhoto, CurrencyPipe, Icon, RouterLink, SpecItem, TranslocoPipe],
  template: `
    <app-car-photo class="car-card__photo" [src]="photoUrl()" [alt]="name()" />
    <div class="car-card__body">
      <div class="car-card__head">
        @if (headingLevel() === 2) {
          <h2 class="car-card__name">{{ name() }}</h2>
        } @else {
          <h3 class="car-card__name">{{ name() }}</h3>
        }
        <app-badge tone="brand" [dot]="false">{{ category() }}</app-badge>
      </div>
      <ul class="car-card__specs" role="list">
        @for (spec of specs(); track spec.label) {
          <li><app-spec-item [icon]="spec.icon" [label]="spec.label" /></li>
        }
      </ul>
      <div class="car-card__divider"></div>
      <div class="car-card__footer">
        <p class="car-card__price">
          <span class="car-card__amount">{{ price() | currency: 'PLN' : 'symbol' : '1.0-2' }}</span>
          <span class="car-card__unit">{{ priceUnit() ?? ('ui.carCard.perDay' | transloco) }}</span>
          @if (priceNote(); as note) {
            <span class="car-card__note">{{ note }}</span>
          }
        </p>
        <a
          app-button
          [routerLink]="link()"
          [queryParams]="queryParams()"
          [attr.aria-label]="'ui.carCard.detailsOf' | transloco: { name: name() }"
        >
          {{ 'ui.carCard.details' | transloco }}
          <app-icon name="arrow-right" [size]="18" />
        </a>
      </div>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      overflow: hidden;
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-sm);
    }

    .car-card__photo {
      height: 196px;
    }

    .car-card__body {
      display: flex;
      flex-direction: column;
      gap: var(--space-16);
      padding: var(--space-20);
    }

    .car-card__head {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--space-8);
    }

    .car-card__name {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
    }

    .car-card__specs {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-16);
    }

    .car-card__divider {
      height: 1px;
      background: var(--color-border-default);
    }

    .car-card__footer {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-12);
    }

    .car-card__price {
      display: flex;
      flex-wrap: wrap;
      align-items: baseline;
      gap: var(--space-4);
    }

    .car-card__amount {
      font: var(--font-price-lg);
      letter-spacing: var(--tracking-price-lg);
    }

    .car-card__unit {
      font: var(--font-body-sm);
      color: var(--color-text-tertiary);
    }

    .car-card__note {
      flex-basis: 100%;
      font: var(--font-body-sm-medium);
      color: var(--color-text-secondary);
    }
  `,
})
export class CarCard {
  readonly name = input.required<string>();
  readonly category = input.required<string>();
  readonly specs = input<readonly CarSpec[]>([]);
  readonly price = input.required<number>();
  /** Text after the price; defaults to "/ doba". With a searched period the page passes e.g. "za 3 doby". */
  readonly priceUnit = input<string | null>(null);
  /** Line under the price, e.g. the price of the whole searched period (RB-06). */
  readonly priceNote = input<string | null>(null);
  readonly photoUrl = input<string | null>(null);
  readonly link = input.required<string | readonly unknown[]>();
  readonly queryParams = input<Record<string, string> | null>(null);
  /** Level of the car name heading: 2 when the card sits right under the page title (h1), else 3. */
  readonly headingLevel = input<2 | 3>(3);
}
