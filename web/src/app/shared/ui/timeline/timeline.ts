import { booleanAttribute, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Icon } from '../icon/icon';

export type TimelineState = 'done' | 'current' | 'upcoming';

/** Timeline of a reservation's status, an ordered list of `app-timeline-item`. */
@Component({
  selector: 'app-timeline',
  template: `<ol class="timeline" role="list" [attr.aria-label]="label()">
    <ng-content />
  </ol>`,
  styles: `
    .timeline {
      display: flex;
      flex-direction: column;
    }
  `,
})
export class Timeline {
  readonly label = input.required<string>();
}

/** Step of the timeline ("Timeline Item" in Figma); `last` hides the line. */
@Component({
  selector: 'app-timeline-item',
  imports: [Icon, TranslocoPipe],
  template: `
    <div class="item__rail" aria-hidden="true">
      <span class="item__dot">
        @if (state() === 'done') {
          <app-icon name="check" [size]="14" />
        }
      </span>
      @if (!last()) {
        <span class="item__line"></span>
      }
    </div>
    <div class="item__text">
      <span class="item__title">{{ title() }}</span>
      @if (meta(); as text) {
        <span class="item__meta">{{ text }}</span>
      }
      <span class="visually-hidden">{{ 'ui.timeline.state.' + state() | transloco }}</span>
    </div>
  `,
  host: {
    role: 'listitem',
    '[class]': '"item item--" + state()',
    '[attr.aria-current]': 'state() === "current" ? "step" : null',
  },
  styles: `
    :host {
      display: flex;
      gap: var(--space-14);
    }

    .item__rail {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: var(--space-4);
    }

    .item__dot {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 24px;
      height: 24px;
      border-radius: var(--radius-full);
    }

    :host(.item--done) .item__dot {
      background: var(--color-bg-brand);
      color: var(--color-icon-inverse);
    }

    :host(.item--current) .item__dot {
      background: var(--color-bg-brand-soft);
    }

    :host(.item--current) .item__dot::after {
      content: '';
      width: 8px;
      height: 8px;
      border-radius: var(--radius-full);
      background: var(--color-bg-brand);
    }

    :host(.item--upcoming) .item__dot {
      background: var(--color-bg-subtle);
    }

    :host(.item--upcoming) .item__dot::after {
      content: '';
      width: 8px;
      height: 8px;
      border-radius: var(--radius-full);
      background: var(--color-bg-muted);
    }

    .item__line {
      width: 2px;
      height: 32px;
      background: var(--color-bg-muted);
    }

    :host(.item--done) .item__line {
      background: var(--color-bg-brand);
    }

    .item__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      padding: var(--space-2) 0 var(--space-12);
    }

    .item__title {
      font: var(--font-body-sm-semibold);
      color: var(--color-text-primary);
    }

    .item__meta {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    :host(.item--upcoming) .item__title {
      color: var(--color-text-tertiary);
    }
  `,
})
export class TimelineItem {
  readonly title = input.required<string>();
  readonly meta = input<string | null>(null);
  readonly state = input<TimelineState>('done');
  readonly last = input(false, { transform: booleanAttribute });
}
