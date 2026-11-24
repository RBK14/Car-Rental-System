import { Component, computed, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Button } from '@shared/ui/button/button';
import {
  CellDef,
  CellStack,
  DataTable,
  type DataTableColumn,
} from '@shared/ui/data-table/data-table';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { ErrorState } from '@shared/ui/states/states';
import { injectListQuery, textFilter, type ListQueryConfig } from '@shared/util/list/list-query';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { CustomersStore } from '../data-access/customers-store';

const LIST: ListQueryConfig<{ search: string | null }> = {
  filters: { search: textFilter('szukaj') },
  sorts: ['lastName', 'firstName', 'email'],
  defaultSort: { field: 'lastName', direction: 'asc' },
};

/**
 * Customers (Figma "Pracownik 08"): search and sorting in the URL. The number of reservations and the balance join
 * the table after CRS-113 and CRS-118 (regenerated client).
 */
@Component({
  selector: 'app-customers-page',
  imports: [
    Avatar,
    Button,
    CellDef,
    CellStack,
    DataTable,
    ErrorState,
    FieldControl,
    FormField,
    PageHeader,
    Pagination,
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
  ],
  providers: [CustomersStore],
  template: `
    <div class="page">
      <app-page-header
        [title]="'staff.customers.heading' | transloco"
        [subtitle]="'staff.customers.subtitle' | transloco"
      />
      <section class="card card--flush">
        <div class="filters">
          <app-form-field
            class="filters__search"
            [label]="'staff.customers.search' | transloco"
            leadingIcon="search"
          >
            <input appInput type="search" [formControl]="search" />
          </app-form-field>
        </div>
        @if (customers.error()) {
          <app-error-state (retry)="customers.reload()" />
        } @else {
          <app-data-table
            [label]="'staff.customers.heading' | transloco"
            [data]="customers.value()?.items ?? []"
            [columns]="columns()"
            [loading]="customers.isLoading()"
            [emptyText]="'staff.customers.empty' | transloco"
            [sort]="query().sort"
            (sortChange)="setSort($event)"
          >
            <ng-template appCell="lastName" let-customer>
              <app-cell-stack [title]="customer.fullName">
                <app-avatar [name]="customer.fullName" />
              </app-cell-stack>
            </ng-template>
            <ng-template appCell="phoneNumber" let-customer>{{
              customer.phoneNumber ?? '—'
            }}</ng-template>
            <ng-template appCell="actions" let-customer>
              <a
                app-button
                variant="secondary"
                size="sm"
                [routerLink]="[paths.customers, customer.id]"
              >
                {{ 'staff.customers.details' | transloco }}
              </a>
            </ng-template>
          </app-data-table>
          @if (customers.value(); as page) {
            <div class="card__footer">
              <app-pagination
                [page]="page.page"
                [pageSize]="page.pageSize"
                [totalCount]="page.totalCount"
                (pageChange)="setPage($event)"
              />
            </div>
          }
        }
      </section>
    </div>
  `,
  styleUrl: './panel-page.scss',
})
export class CustomersPage {
  private readonly store = inject(CustomersStore);
  private readonly transloco = inject(TranslocoService);
  private readonly list = injectListQuery(LIST);

  protected readonly query = this.list.query;
  protected readonly customers = this.store.list(this.query);
  protected readonly setSort = this.list.setSort;
  protected readonly setPage = this.list.setPage;
  protected readonly paths = PanelPaths;

  protected readonly search = new FormControl(this.query().filters.search ?? '', {
    nonNullable: true,
  });

  protected readonly columns = computed<readonly DataTableColumn[]>(() => {
    const t = (key: string) => this.transloco.translate(`staff.customers.table.${key}`);
    return [
      { key: 'lastName', label: t('name'), sortable: true },
      { key: 'email', label: t('email'), sortable: true },
      { key: 'phoneNumber', label: t('phone') },
      { key: 'actions', label: t('actions'), hideLabel: true, align: 'end' },
    ];
  });

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe((search) => this.list.setFilters({ search: search.trim() || null }));
  }
}
