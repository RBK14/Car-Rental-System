import { CdkTableModule } from '@angular/cdk/table';
import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  contentChildren,
  Directive,
  inject,
  input,
  model,
  TemplateRef,
} from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import type { SortState } from '@shared/util/paging/page';
import { Icon } from '../icon/icon';
import { Skeleton } from '../states/skeleton';

export interface DataTableColumn {
  /** Field of the row shown by default, the id of the column and its `sort` field. */
  readonly key: string;
  readonly label: string;
  readonly sortable?: boolean;
  readonly align?: 'start' | 'end';
  readonly width?: string;
  /** Hide the header text (e.g. the actions column); it stays for screen readers. */
  readonly hideLabel?: boolean;
}

/** Custom content of a column's cells: `<ng-template appCell="status" let-row>…</ng-template>`. */
@Directive({ selector: 'ng-template[appCell]' })
export class CellDef {
  readonly key = input.required<string>({ alias: 'appCell' });
  readonly template = inject<TemplateRef<{ $implicit: unknown }>>(TemplateRef);
}

/**
 * Data table on CDK Table ("Table Cell" in Figma): header cells sort the list (`aria-sort`), cells show the row field
 * or a template (`appCell`) built from the cell types of the design (`app-cell-stack`, `app-badge`, icon buttons).
 * Shows skeleton rows while loading and the empty text without rows.
 */
@Component({
  selector: 'app-data-table',
  imports: [CdkTableModule, Icon, NgTemplateOutlet, Skeleton, TranslocoPipe],
  template: `
    <div class="table-wrapper" [attr.aria-busy]="loading() || null">
      <table cdk-table class="table" [dataSource]="rows()" [attr.aria-label]="label()">
        @for (column of columns(); track column.key) {
          <ng-container [cdkColumnDef]="column.key">
            <th
              cdk-header-cell
              *cdkHeaderCellDef
              class="table__header"
              [class.table__cell--end]="column.align === 'end'"
              [style.width]="column.width ?? null"
              [attr.aria-sort]="ariaSort(column)"
            >
              @if (column.sortable) {
                <button type="button" class="table__sort" (click)="toggleSort(column.key)">
                  {{ column.label }}
                  <app-icon name="sort" [size]="14" />
                </button>
              } @else {
                <span [class.visually-hidden]="column.hideLabel">{{ column.label }}</span>
              }
            </th>
            <td
              cdk-cell
              *cdkCellDef="let row"
              class="table__cell"
              [class.table__cell--end]="column.align === 'end'"
            >
              @if (loading()) {
                <app-skeleton height="16px" />
              } @else if (templates().get(column.key); as template) {
                <ng-container *ngTemplateOutlet="template; context: { $implicit: row }" />
              } @else {
                {{ valueOf(row, column.key) }}
              }
            </td>
          </ng-container>
        }
        <tr cdk-header-row *cdkHeaderRowDef="columnKeys()"></tr>
        <tr cdk-row *cdkRowDef="let row; columns: columnKeys()" class="table__row"></tr>
        <tr *cdkNoDataRow>
          <td class="table__empty" [attr.colspan]="columns().length">
            {{ emptyText() ?? ('ui.dataTable.empty' | transloco) }}
          </td>
        </tr>
      </table>
    </div>
  `,
  styles: `
    :host {
      display: block;
      overflow: hidden;
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }

    .table-wrapper {
      overflow-x: auto;
    }

    .table {
      width: 100%;
      border-collapse: collapse;
    }

    .table__header {
      height: 44px;
      padding: 0 var(--space-16);
      border-bottom: 1px solid var(--color-border-default);
      background: var(--color-bg-subtle);
      font: var(--font-caption-semibold);
      color: var(--color-text-tertiary);
      text-align: left;
      white-space: nowrap;
    }

    .table__sort {
      display: inline-flex;
      align-items: center;
      gap: var(--space-4);
      padding: 0;
      border: 0;
      background: none;
      font: inherit;
      color: inherit;
    }

    .table__sort:hover {
      color: var(--color-text-primary);
    }

    [aria-sort='ascending'] .table__sort,
    [aria-sort='descending'] .table__sort {
      color: var(--color-text-primary);
    }

    .table__cell {
      height: 64px;
      padding: 0 var(--space-16);
      border-bottom: 1px solid var(--color-border-default);
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }

    .table__cell--end {
      text-align: right;
    }

    .table__row:last-child .table__cell {
      border-bottom: 0;
    }

    .table__row:hover .table__cell {
      background: var(--color-bg-canvas);
    }

    .table__empty {
      padding: var(--space-40) var(--space-16);
      font: var(--font-body-sm);
      color: var(--color-text-tertiary);
      text-align: center;
    }
  `,
})
export class DataTable<T> {
  readonly label = input.required<string>();
  readonly data = input.required<readonly T[]>();
  readonly columns = input.required<readonly DataTableColumn[]>();
  readonly sort = model<SortState | null>(null);
  readonly loading = input(false);
  readonly emptyText = input<string | null>(null);
  /** Number of skeleton rows while loading without data. */
  readonly skeletonRows = input(5);

  private readonly cellDefs = contentChildren(CellDef);

  protected readonly templates = computed(
    () => new Map(this.cellDefs().map((def) => [def.key(), def.template])),
  );
  protected readonly columnKeys = computed(() => this.columns().map((column) => column.key));
  protected readonly rows = computed<readonly unknown[]>(() =>
    this.loading() && this.data().length === 0
      ? Array.from({ length: this.skeletonRows() }, (_, index) => ({ skeleton: index }))
      : this.data(),
  );

  protected ariaSort(column: DataTableColumn): string | null {
    if (!column.sortable) {
      return null;
    }
    const sort = this.sort();
    if (sort?.field !== column.key) {
      return 'none';
    }
    return sort.direction === 'asc' ? 'ascending' : 'descending';
  }

  protected toggleSort(field: string): void {
    const sort = this.sort();
    this.sort.set(
      sort?.field === field && sort.direction === 'asc'
        ? { field, direction: 'desc' }
        : { field, direction: 'asc' },
    );
  }

  protected valueOf(row: unknown, key: string): unknown {
    return typeof row === 'object' && row !== null ? (row as Record<string, unknown>)[key] : null;
  }
}

/**
 * Two lines of a table cell (Strong, User and Vehicle cells in Figma): a strong text and an optional description, with
 * an optional avatar or car photo projected before them.
 */
@Component({
  selector: 'app-cell-stack',
  template: `
    <ng-content />
    <span class="cell-stack__text">
      <span class="cell-stack__title">{{ title() }}</span>
      @if (subtitle(); as text) {
        <span class="cell-stack__subtitle">{{ text }}</span>
      }
    </span>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      min-width: 0;
    }

    .cell-stack__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      min-width: 0;
    }

    .cell-stack__title {
      overflow: hidden;
      font: var(--font-body-sm-semibold);
      color: var(--color-text-primary);
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .cell-stack__subtitle {
      overflow: hidden;
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
})
export class CellStack {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);
}
