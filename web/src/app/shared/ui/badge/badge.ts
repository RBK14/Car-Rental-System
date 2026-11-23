import { booleanAttribute, Component, input } from '@angular/core';

export type BadgeTone = 'success' | 'warning' | 'danger' | 'info' | 'neutral' | 'brand' | 'violet';

/** Status or category label ("Badge" in Figma). `dot` for statuses, without it for categories. */
@Component({
  selector: 'app-badge',
  template: `
    @if (dot()) {
      <span class="badge__dot" aria-hidden="true"></span>
    }
    <ng-content />
  `,
  host: { '[class]': '"badge badge--" + tone()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-6);
      padding: var(--space-4) var(--space-10);
      border-radius: var(--radius-full);
      font: var(--font-caption-semibold);
      white-space: nowrap;
      background: var(--badge-bg);
      color: var(--badge-text);
    }

    .badge__dot {
      width: 6px;
      height: 6px;
      border-radius: var(--radius-full);
      background: var(--badge-dot);
    }

    :host(.badge--success) {
      --badge-bg: var(--color-bg-success-subtle);
      --badge-text: var(--color-text-success);
      --badge-dot: var(--color-dot-success);
    }

    :host(.badge--warning) {
      --badge-bg: var(--color-bg-warning-subtle);
      --badge-text: var(--color-text-warning);
      --badge-dot: var(--color-dot-warning);
    }

    :host(.badge--danger) {
      --badge-bg: var(--color-bg-danger-subtle);
      --badge-text: var(--color-text-danger);
      --badge-dot: var(--color-dot-danger);
    }

    :host(.badge--info) {
      --badge-bg: var(--color-bg-info-subtle);
      --badge-text: var(--color-text-info);
      --badge-dot: var(--color-dot-info);
    }

    :host(.badge--neutral) {
      --badge-bg: var(--color-bg-subtle);
      --badge-text: var(--color-text-secondary);
      --badge-dot: var(--color-dot-neutral);
    }

    :host(.badge--brand) {
      --badge-bg: var(--color-bg-brand-soft);
      --badge-text: var(--color-text-brand);
      --badge-dot: var(--color-dot-success);
    }

    :host(.badge--violet) {
      --badge-bg: var(--color-bg-violet-subtle);
      --badge-text: var(--color-text-violet);
      --badge-dot: var(--color-dot-violet);
    }
  `,
})
export class Badge {
  readonly tone = input<BadgeTone>('neutral');
  readonly dot = input(true, { transform: booleanAttribute });
}
