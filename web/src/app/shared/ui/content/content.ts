import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

/** Benefit or process step tile ("Feature Item" in Figma). */
@Component({
  selector: 'app-feature-item',
  imports: [Icon],
  template: `
    <div class="feature__top">
      <span class="feature__icon"><app-icon [name]="icon()" [size]="24" /></span>
      @if (step(); as number) {
        <span class="feature__step">{{ number }}</span>
      }
    </div>
    <h3 class="feature__title">{{ title() }}</h3>
    <p class="feature__body"><ng-content /></p>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-16);
      padding: var(--space-24);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }

    .feature__top {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .feature__icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 48px;
      height: 48px;
      border-radius: var(--radius-md);
      background: var(--color-bg-brand-subtle);
      color: var(--color-icon-brand);
    }

    .feature__step {
      font: var(--font-overline);
      letter-spacing: var(--tracking-overline);
      color: var(--color-text-brand);
    }

    .feature__title {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
    }

    .feature__body {
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }
  `,
})
export class FeatureItem {
  readonly icon = input.required<IconName>();
  readonly title = input.required<string>();
  readonly step = input<string | null>(null);
}

/** Vehicle parameter tile on the car details ("Spec Tile" in Figma). */
@Component({
  selector: 'app-spec-tile',
  imports: [Icon],
  template: `
    <span class="spec-tile__icon"><app-icon [name]="icon()" [size]="20" /></span>
    <span class="spec-tile__text">
      <span class="spec-tile__label">{{ label() }}</span>
      <span class="spec-tile__value">{{ value() }}</span>
    </span>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      padding: var(--space-16);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-md);
      background: var(--color-bg-surface);
    }

    .spec-tile__icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
      width: 40px;
      height: 40px;
      border-radius: var(--radius-sm);
      background: var(--color-bg-subtle);
      color: var(--color-icon-default);
    }

    .spec-tile__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }

    .spec-tile__label {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .spec-tile__value {
      font: var(--font-body-md-semibold);
    }
  `,
})
export class SpecTile {
  readonly icon = input.required<IconName>();
  readonly label = input.required<string>();
  readonly value = input.required<string>();
}

/** KPI tile of the dashboard ("Metric Card" in Figma); the change badge is projected. */
@Component({
  selector: 'app-metric-card',
  imports: [Icon],
  template: `
    <div class="metric__top">
      @if (headingLevel() === 2) {
        <h2 class="metric__label">{{ label() }}</h2>
      } @else {
        <h3 class="metric__label">{{ label() }}</h3>
      }
      <span class="metric__icon"><app-icon [name]="icon()" [size]="20" /></span>
    </div>
    <p class="metric__value">{{ value() }}</p>
    <div class="metric__delta"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      padding: var(--space-20);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-xs);
    }

    .metric__top {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .metric__label {
      font: var(--font-body-sm-medium);
      color: var(--color-text-secondary);
    }

    .metric__icon {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 40px;
      height: 40px;
      border-radius: var(--radius-md);
      background: var(--color-bg-brand-subtle);
      color: var(--color-icon-brand);
    }

    .metric__value {
      font: var(--font-metric);
      letter-spacing: var(--tracking-metric);
    }

    .metric__delta {
      display: flex;
      align-items: center;
      gap: var(--space-6);
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .metric__delta:empty {
      display: none;
    }
  `,
})
export class MetricCard {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly icon = input.required<IconName>();
  /** Level of the label heading: 2 when the tile sits right under the page title (h1), else 3. */
  readonly headingLevel = input<2 | 3>(3);
}

/** Label and value in a details card ("Key Value" in Figma). */
@Component({
  selector: 'app-key-value',
  template: `
    <span class="kv__label">{{ label() }}</span>
    <span class="kv__value">
      @if (value() !== null) {
        {{ value() }}
      } @else {
        <ng-content />
      }
    </span>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
    }

    .kv__label {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .kv__value {
      font: var(--font-body-md-semibold);
      color: var(--color-text-primary);
    }
  `,
})
export class KeyValue {
  readonly label = input.required<string>();
  /** The value; without it the projected content is the value. */
  readonly value = input<string | number | null>(null);
}
