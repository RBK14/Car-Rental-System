import { Component, computed, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

export type AlertTone = 'info' | 'success' | 'warning' | 'danger';

const ICONS: Record<AlertTone, IconName> = {
  info: 'info',
  success: 'check-circle',
  warning: 'alert',
  danger: 'alert',
};

/**
 * Inline message ("Alert" in Figma). Danger alerts interrupt screen readers (`role="alert"`), the others are a polite
 * `status`. The body is projected.
 */
@Component({
  selector: 'app-alert',
  imports: [Icon],
  template: `
    <app-icon class="alert__icon" [name]="icon()" [size]="20" />
    <div class="alert__text">
      @if (title(); as text) {
        <p class="alert__title">{{ text }}</p>
      }
      <div class="alert__body"><ng-content /></div>
    </div>
  `,
  host: {
    '[class]': '"alert alert--" + tone()',
    '[attr.role]': 'tone() === "danger" ? "alert" : "status"',
  },
  styles: `
    :host {
      display: flex;
      align-items: flex-start;
      gap: var(--space-12);
      padding: var(--space-16);
      border-radius: var(--radius-md);
      background: var(--alert-bg);
      font: var(--font-body-sm);
    }

    .alert__icon {
      color: var(--alert-accent);
    }

    .alert__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }

    .alert__title {
      font: var(--font-body-sm-semibold);
      color: var(--alert-accent);
    }

    .alert__body {
      color: var(--color-text-secondary);
    }

    :host(.alert--info) {
      --alert-bg: var(--color-bg-info-subtle);
      --alert-accent: var(--color-text-info);
    }

    :host(.alert--success) {
      --alert-bg: var(--color-bg-success-subtle);
      --alert-accent: var(--color-text-success);
    }

    :host(.alert--warning) {
      --alert-bg: var(--color-bg-warning-subtle);
      --alert-accent: var(--color-text-warning);
    }

    :host(.alert--danger) {
      --alert-bg: var(--color-bg-danger-subtle);
      --alert-accent: var(--color-text-danger);
    }
  `,
})
export class Alert {
  readonly tone = input<AlertTone>('info');
  readonly title = input<string | null>(null);

  protected readonly icon = computed(() => ICONS[this.tone()]);
}
