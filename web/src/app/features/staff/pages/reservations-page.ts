import { CurrencyPipe } from '@angular/common';
import { Component, computed, DestroyRef, inject, input } from '@angular/core';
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
import { ReservationStatus } from '@shared/ui/status/status';
import { Tab, Tabs } from '@shared/ui/tabs/tabs';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import {
  enumFilter,
  injectListQuery,
  textFilter,
  type FilterParam,
  type ListQueryConfig,
} from '@shared/util/list/list-query';
import type { ReservationStatusValue } from '@shared/util/reservations/reservation-actions';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { StaffReservationsStore } from '../data-access/staff-reservations-store';
import {
  RESERVATION_STATUSES,
  type ReservationFilters,
  type ReservationView,
} from '../models/reservations';

const DATE = /^\d{4}-\d{2}-\d{2}$/;

function dateFilter(param: string): FilterParam<string | null> {
  return {
    param,
    parse: (value) => (value && DATE.test(value) ? value : null),
    serialize: (value) => value,
  };
}

const LIST: ListQueryConfig<ReservationFilters> = {
  filters: {
    search: textFilter('szukaj'),
    status: enumFilter('status', RESERVATION_STATUSES),
    from: dateFilter('od'),
    to: dateFilter('do'),
  },
  sorts: ['startAt', 'endAt', 'createdAt', 'number', 'totalPrice'],
  defaultSort: { field: 'startAt', direction: 'asc' },
};

/** Tabs of each view: the statuses it shows; the first is the default ("all" is no status). */
const VIEW_TABS: Record<ReservationView, readonly (ReservationStatusValue | 'all')[]> = {
  all: ['all', ...RESERVATION_STATUSES],
  // Cars to issue: confirmed reservations (RB-09).
  issues: ['Confirmed'],
  // Cars to take back: issued and late (RB-10, RB-31).
  returns: ['CarIssued', 'LateReturn'],
};

/**
 * Reservation list of the panel (Figma "Pracownik 02"), also as the "Wydania" and "Zwroty" views. Tabs with counts,
 * search and term in the URL; counts and lists come from the backend, which also decides "today" (CRS-122).
 */
@Component({
  selector: 'app-reservations-page',
  imports: [
    Avatar,
    BusinessDatePipe,
    Button,
    CellDef,
    CellStack,
    CurrencyPipe,
    DataTable,
    ErrorState,
    FieldControl,
    FormField,
    PageHeader,
    Pagination,
    ReactiveFormsModule,
    ReservationStatus,
    RouterLink,
    Tab,
    Tabs,
    TranslocoPipe,
  ],
  providers: [StaffReservationsStore],
  templateUrl: './reservations-page.html',
  styleUrl: './panel-page.scss',
})
export class ReservationsPage {
  /** Route data: which view of the list. */
  readonly view = input<ReservationView>('all');

  private readonly store = inject(StaffReservationsStore);
  private readonly transloco = inject(TranslocoService);

  private readonly list = injectListQuery(LIST);
  protected readonly query = this.list.query;
  protected readonly paths = PanelPaths;

  protected readonly tabs = computed(() => VIEW_TABS[this.view()]);
  /** The status of the list: the chosen tab, or the default of the view. */
  protected readonly status = computed<ReservationStatusValue | 'all'>(() => {
    const chosen = this.query().filters.status;
    return chosen && this.tabs().includes(chosen) ? chosen : this.tabs()[0]!;
  });
  private readonly effectiveQuery = computed(() => {
    const query = this.query();
    const status = this.status();
    return { ...query, filters: { ...query.filters, status: status === 'all' ? null : status } };
  });
  protected readonly reservations = this.store.list(this.effectiveQuery);
  protected readonly counts = this.store.counts(computed(() => this.query().filters));

  protected readonly search = new FormControl(this.query().filters.search ?? '', {
    nonNullable: true,
  });

  protected readonly columns = computed<readonly DataTableColumn[]>(() => {
    const t = (key: string) => this.transloco.translate(`staff.reservations.table.${key}`);
    return [
      { key: 'number', label: t('number'), sortable: true },
      { key: 'customer', label: t('customer') },
      { key: 'car', label: t('car') },
      { key: 'startAt', label: t('term'), sortable: true },
      { key: 'totalPrice', label: t('total'), sortable: true, align: 'end' },
      { key: 'balance', label: t('balance'), align: 'end' },
      { key: 'status', label: t('status') },
      { key: 'actions', label: t('actions'), hideLabel: true, align: 'end' },
    ];
  });

  protected readonly title = computed(() => `staff.reservations.views.${this.view()}.title`);
  protected readonly subtitle = computed(() => `staff.reservations.views.${this.view()}.subtitle`);

  protected readonly setSort = this.list.setSort;
  protected readonly setPage = this.list.setPage;

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe((search) => this.list.setFilters({ search: search.trim() || null }));
  }

  protected countOf(tab: ReservationStatusValue | 'all'): number | null {
    return this.counts.value()?.[tab] ?? null;
  }

  protected changeTab(tab: string | null): void {
    const status = (RESERVATION_STATUSES as readonly (string | null)[]).includes(tab)
      ? (tab as ReservationStatusValue)
      : null;
    this.list.setFilters({ status: status === this.tabs()[0] ? null : status });
  }

  protected setDate(key: 'from' | 'to', event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.list.setFilters({ [key]: value || null });
  }
}
