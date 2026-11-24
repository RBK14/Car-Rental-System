import { Component, computed, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { IconButton } from '../icon-button/icon-button';

/** Page numbers to show: the first, the last and the neighbours of the current page, gaps as `null`. */
export function visiblePages(page: number, pageCount: number): (number | null)[] {
  const pages = new Set([1, pageCount, page - 1, page, page + 1]);
  const sorted = [...pages].filter((p) => p >= 1 && p <= pageCount).sort((a, b) => a - b);

  const result: (number | null)[] = [];
  for (const p of sorted) {
    const previous = result.at(-1);
    if (typeof previous === 'number' && p - previous > 1) {
      result.push(p - previous === 2 ? previous + 1 : null);
    }
    result.push(p);
  }
  return result;
}

/** Table footer with paging ("Pagination" in Figma): the range shown and the page buttons. */
@Component({
  selector: 'app-pagination',
  imports: [IconButton, TranslocoPipe],
  template: `
    <p class="pagination__summary" aria-live="polite">
      {{ 'ui.pagination.summary' | transloco: { from: from(), to: to(), total: totalCount() } }}
    </p>
    <nav class="pagination__pages" [attr.aria-label]="'ui.pagination.label' | transloco">
      <button
        app-icon-button
        type="button"
        icon="chevron-left"
        [disabled]="page() <= 1"
        (click)="go(page() - 1)"
      >
        {{ 'ui.pagination.previous' | transloco }}
      </button>
      @for (item of pages(); track $index) {
        @if (item === null) {
          <span class="pagination__gap" aria-hidden="true">…</span>
        } @else {
          <button
            type="button"
            class="pagination__page"
            [attr.aria-current]="item === page() ? 'page' : null"
            [attr.aria-label]="'ui.pagination.page' | transloco: { page: item, count: pageCount() }"
            (click)="go(item)"
          >
            {{ item }}
          </button>
        }
      }
      <button
        app-icon-button
        type="button"
        icon="chevron-right"
        [disabled]="page() >= pageCount()"
        (click)="go(page() + 1)"
      >
        {{ 'ui.pagination.next' | transloco }}
      </button>
    </nav>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-12);
      padding: var(--space-14) var(--space-16);
      background: var(--color-bg-surface);
    }

    .pagination__summary {
      font: var(--font-body-sm);
      color: var(--color-text-tertiary);
    }

    .pagination__pages {
      display: flex;
      align-items: center;
      gap: var(--space-4);
    }

    .pagination__page,
    .pagination__gap {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 36px;
      height: 36px;
      border: 0;
      border-radius: var(--radius-sm);
      background: transparent;
      font: var(--font-body-sm-semibold);
      color: var(--color-text-secondary);
    }

    .pagination__page:hover {
      background: var(--color-bg-hover);
    }

    .pagination__page[aria-current='page'] {
      background: var(--color-bg-brand-subtle);
      color: var(--color-text-brand);
    }
  `,
})
export class Pagination {
  /** Current page, from 1. */
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly pageChange = output<number>();

  protected readonly pageCount = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize())),
  );
  protected readonly from = computed(() =>
    this.totalCount() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1,
  );
  protected readonly to = computed(() =>
    Math.min(this.page() * this.pageSize(), this.totalCount()),
  );
  protected readonly pages = computed(() => visiblePages(this.page(), this.pageCount()));

  protected go(page: number): void {
    if (page !== this.page() && page >= 1 && page <= this.pageCount()) {
      this.pageChange.emit(page);
    }
  }
}
