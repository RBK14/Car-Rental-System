import { DecimalPipe } from '@angular/common';
import { Component, computed, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Button } from '@shared/ui/button/button';
import { CarPhoto } from '@shared/ui/car-photo/car-photo';
import { MetricCard } from '@shared/ui/content/content';
import {
  CellDef,
  CellStack,
  DataTable,
  type DataTableColumn,
} from '@shared/ui/data-table/data-table';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { Icon } from '@shared/ui/icon/icon';
import { IconButton } from '@shared/ui/icon-button/icon-button';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { ErrorState } from '@shared/ui/states/states';
import { CarStatus } from '@shared/ui/status/status';
import { FUEL_TYPES, TRANSMISSIONS } from '@shared/util/cars/car-enums';
import {
  enumFilter,
  idFilter,
  injectListQuery,
  textFilter,
  type ListQueryConfig,
} from '@shared/util/list/list-query';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { FleetStore } from '../data-access/fleet-store';
import { STORED_CAR_STATUSES, type FleetFilters } from '../models/fleet';

const LIST: ListQueryConfig<FleetFilters> = {
  filters: {
    search: textFilter('szukaj'),
    status: enumFilter('status', STORED_CAR_STATUSES),
    categoryId: idFilter('kategoria'),
    makeId: idFilter('marka'),
    transmission: enumFilter('skrzynia', TRANSMISSIONS),
    fuelType: enumFilter('paliwo', FUEL_TYPES),
  },
  sorts: ['registrationNumber', 'make', 'model', 'category', 'seats', 'mileage'],
  defaultSort: { field: 'registrationNumber', direction: 'asc' },
};

type SelectFilter = Exclude<keyof FleetFilters, 'search'>;

/**
 * Cars of the fleet (Figma "Pracownik 06"): summary tiles, filters in the URL and the table. Until CRS-111 the list
 * shows the stored statuses; the derived ones (reserved, rented, late) need no change here.
 */
@Component({
  selector: 'app-fleet-cars-page',
  imports: [
    Button,
    CarPhoto,
    CarStatus,
    CellDef,
    CellStack,
    DataTable,
    DecimalPipe,
    ErrorState,
    FieldControl,
    FormField,
    Icon,
    IconButton,
    MetricCard,
    PageHeader,
    Pagination,
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
  ],
  providers: [FleetStore],
  templateUrl: './fleet-cars-page.html',
  styleUrl: './staff-page.scss',
})
export class FleetCarsPage {
  private readonly store = inject(FleetStore);
  private readonly transloco = inject(TranslocoService);

  private readonly list = injectListQuery(LIST);
  protected readonly query = this.list.query;
  protected readonly cars = this.store.list(this.query);
  protected readonly summary = this.store.summary();
  protected readonly categories = this.store.categories();
  protected readonly makes = this.store.makes();
  protected readonly setSort = this.list.setSort;
  protected readonly setPage = this.list.setPage;

  protected readonly paths = PanelPaths;
  protected readonly statuses = STORED_CAR_STATUSES;
  protected readonly transmissions = TRANSMISSIONS;
  protected readonly fuelTypes = FUEL_TYPES;

  protected readonly search = new FormControl(this.query().filters.search ?? '', {
    nonNullable: true,
  });

  protected readonly columns = computed<readonly DataTableColumn[]>(() => {
    const t = (key: string) => this.transloco.translate(`staff.cars.table.${key}`);
    return [
      { key: 'registrationNumber', label: t('car'), sortable: true },
      { key: 'category', label: t('category'), sortable: true },
      { key: 'transmission', label: t('transmission') },
      { key: 'fuelType', label: t('fuelType') },
      { key: 'seats', label: t('seats'), sortable: true, align: 'end' },
      { key: 'mileage', label: t('mileage'), sortable: true, align: 'end' },
      { key: 'status', label: t('status') },
      { key: 'actions', label: t('actions'), hideLabel: true, align: 'end' },
    ];
  });

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe((search) => this.list.setFilters({ search: search.trim() || null }));
  }

  protected filterValue(key: SelectFilter): string {
    const value = this.query().filters[key];
    return value === null ? '' : String(value);
  }

  protected setFilter(key: SelectFilter, event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    const parsed = key === 'categoryId' || key === 'makeId' ? Number(value) || null : value || null;
    this.list.setFilters({ [key]: parsed } as Partial<FleetFilters>);
  }

  protected clearFilters(): void {
    this.search.setValue('', { emitEvent: false });
    this.list.setFilters({
      search: null,
      status: null,
      categoryId: null,
      makeId: null,
      transmission: null,
      fuelType: null,
    });
  }
}
