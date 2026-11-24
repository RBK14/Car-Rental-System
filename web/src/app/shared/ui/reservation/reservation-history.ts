import { Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { Timeline, TimelineItem } from '../timeline/timeline';

/** One operation on a reservation, also those without a change of status (car replaced, term extended, payment). */
export interface HistoryEntry {
  readonly id: number;
  /** Event of the API (`Created`, `Paid`, `CarReplaced`, …); its name is under `enums.ReservationEvent`. */
  readonly event: string;
  readonly at: string;
  /** Details for the reader, e.g. the new return date or the penalty with its reason. */
  readonly detail: string | null;
}

/** History of a reservation, newest last, on the timeline of the design system. */
@Component({
  selector: 'app-reservation-history',
  imports: [BusinessDatePipe, Timeline, TimelineItem, TranslocoPipe],
  template: `
    @if (entries().length) {
      <app-timeline [label]="label() ?? ('ui.reservationHistory.label' | transloco)">
        @for (entry of entries(); track entry.id; let last = $last) {
          <app-timeline-item
            [title]="'enums.ReservationEvent.' + entry.event | transloco"
            [meta]="
              (entry.at | businessDate: 'd MMM y, HH:mm') +
              (entry.detail ? ' · ' + entry.detail : '')
            "
            state="done"
            [last]="last"
          />
        }
      </app-timeline>
    } @else {
      <p class="history__empty">{{ 'ui.reservationHistory.empty' | transloco }}</p>
    }
  `,
  styles: `
    .history__empty {
      font: var(--font-body-sm);
      color: var(--color-text-tertiary);
    }
  `,
})
export class ReservationHistory {
  readonly entries = input.required<readonly HistoryEntry[]>();
  readonly label = input<string | null>(null);
}
