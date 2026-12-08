import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '../button/button';
import { CarPhoto } from '../car-photo/car-photo';
import { Icon } from '../icon/icon';

/**
 * Reservation of a customer ("Reservation Card" in Figma): photo, number with the status (projected into `[cardStatus]`,
 * `app-reservation-status`), car, period, place, amount and "Szczegóły".
 */
@Component({
  selector: 'app-reservation-card',
  imports: [Button, CarPhoto, CurrencyPipe, Icon, RouterLink, TranslocoPipe],
  template: `
    <app-car-photo class="reservation-card__photo" size="sm" [src]="photoUrl()" [alt]="carName()" />
    <div class="reservation-card__info">
      <div class="reservation-card__top">
        <span class="reservation-card__number">{{ number() }}</span>
        <ng-content select="[cardStatus]" />
      </div>
      @if (headingLevel() === 2) {
        <h2 class="reservation-card__name">{{ carName() }}</h2>
      } @else {
        <h3 class="reservation-card__name">{{ carName() }}</h3>
      }
      <div class="reservation-card__meta">
        <span class="reservation-card__meta-item">
          <app-icon name="calendar" [size]="16" />
          {{ period() }}
        </span>
        @if (place(); as text) {
          <span class="reservation-card__meta-item">
            <app-icon name="map-pin" [size]="16" />
            {{ text }}
          </span>
        }
      </div>
    </div>
    <div class="reservation-card__right">
      <p class="reservation-card__price">
        <span class="reservation-card__total">{{
          total() | currency: 'PLN' : 'symbol' : '1.0-2'
        }}</span>
        @if (priceNote(); as note) {
          <span class="reservation-card__note">{{ note }}</span>
        }
      </p>
      <ng-content select="[cardActions]" />
      <a
        app-button
        variant="secondary"
        size="sm"
        [routerLink]="link()"
        [attr.aria-label]="'ui.reservationCard.detailsOf' | transloco: { number: number() }"
      >
        {{ 'ui.reservationCard.details' | transloco }}
        <app-icon name="chevron-right" [size]="16" />
      </a>
    </div>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--space-20);
      padding: var(--space-16);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-xs);
    }

    .reservation-card__photo {
      flex-shrink: 0;
      width: 168px;
      height: 112px;
      border-radius: var(--radius-md);
    }

    .reservation-card__info {
      display: flex;
      flex: 1 1 auto;
      flex-direction: column;
      gap: var(--space-10);
      min-width: 0;
    }

    .reservation-card__top {
      display: flex;
      align-items: center;
      gap: var(--space-10);
    }

    .reservation-card__number {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .reservation-card__name {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
    }

    .reservation-card__meta {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-6) var(--space-20);
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }

    .reservation-card__meta-item {
      display: inline-flex;
      align-items: center;
      gap: var(--space-6);
      color: var(--color-text-secondary);
    }

    .reservation-card__meta-item app-icon {
      color: var(--color-icon-default);
    }

    .reservation-card__right {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
      gap: var(--space-10);
    }

    .reservation-card__price {
      display: flex;
      flex-direction: column;
      align-items: flex-end;
    }

    .reservation-card__total {
      font: var(--font-h3);
      letter-spacing: var(--tracking-h3);
    }

    .reservation-card__note {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    @media (width < 768px) {
      :host {
        flex-wrap: wrap;
      }

      .reservation-card__photo {
        width: 100%;
        height: 160px;
      }

      .reservation-card__right {
        width: 100%;
        flex-direction: row;
        justify-content: space-between;
        align-items: center;
      }
    }
  `,
})
export class ReservationCard {
  readonly number = input.required<string>();
  readonly carName = input.required<string>();
  /** Formatted period, e.g. "20.11.2026, 10:00 → 23.11.2026, 10:00". */
  readonly period = input.required<string>();
  readonly place = input<string | null>(null);
  readonly total = input.required<number>();
  /** E.g. "3 doby · opłacono". */
  readonly priceNote = input<string | null>(null);
  readonly photoUrl = input<string | null>(null);
  readonly link = input.required<string | readonly unknown[]>();
  /** Level of the car name heading: 2 when the card sits right under the page title (h1), else 3. */
  readonly headingLevel = input<2 | 3>(3);
}
