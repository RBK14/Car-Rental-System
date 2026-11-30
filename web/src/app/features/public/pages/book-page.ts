import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, LOCALE_ID } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Button } from '@shared/ui/button/button';
import { CarCard } from '@shared/ui/car-card/car-card';
import { FiltersPanel } from '@shared/ui/filters-panel/filters-panel';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { RangeSlider, type Range } from '@shared/ui/slider/range-slider';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { Badge } from '@shared/ui/badge/badge';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import { toBusinessIso } from '@shared/util/dates/rental-period';
import { map } from 'rxjs';
import { CatalogStore } from '../data-access/catalog-store';
import {
  parseSearchCriteria,
  periodOf,
  periodQueryParams,
  toQueryParams,
} from '../data-access/search-criteria';
import {
  CATALOG_SORTS,
  EMPTY_FILTERS,
  type CatalogCar,
  type CatalogFilterValues,
  type CatalogSort,
  type RentalMoments,
} from '../models/catalog';
import { CarSpecsPipe } from '../ui/car-specs';
import { PeriodSearch } from '../ui/period-search';

const SEATS = [2, 4, 5, 7, 9] as const;

/**
 * Cars free in a period (Figma "02 Lista dostępnych samochodów"). The period, filters, order and page are in the URL
 * (web/AGENTS.md), so the results survive a reload and can be shared; the page only renders them.
 */
@Component({
  selector: 'app-book-page',
  imports: [
    Badge,
    Button,
    CarCard,
    CarSpecsPipe,
    EmptyState,
    ErrorState,
    FieldControl,
    FiltersPanel,
    FormField,
    Icon,
    PageHeader,
    Pagination,
    PeriodSearch,
    RangeSlider,
    ReactiveFormsModule,
    Skeleton,
    TranslocoPipe,
  ],
  providers: [CurrencyPipe],
  templateUrl: './book-page.html',
  styleUrl: './book-page.scss',
})
export class BookPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly store = inject(CatalogStore);
  private readonly transloco = inject(TranslocoService);
  private readonly currency = inject(CurrencyPipe);
  private readonly locale = inject(LOCALE_ID);

  protected readonly criteria = toSignal(this.route.queryParams.pipe(map(parseSearchCriteria)), {
    initialValue: parseSearchCriteria(this.route.snapshot.queryParams),
  });
  protected readonly period = computed(() => periodOf(this.criteria()));
  protected readonly periodParams = computed(() => {
    const period = this.period();
    return period ? periodQueryParams(period) : null;
  });

  protected readonly filters = this.store.filters();
  protected readonly results = this.store.search(this.criteria);

  /** 400 for the period (e.g. a hand-edited URL with the return before the pickup) is shown at the search bar. */
  protected readonly periodError = computed(() =>
    this.results.errorStatus() === 400 ? this.results.errorCode() : null,
  );
  protected readonly failed = computed(
    () => this.results.error() !== null && this.results.errorStatus() !== 400,
  );

  protected readonly sorts = CATALOG_SORTS;
  protected readonly seats = SEATS;
  protected readonly sortControl = new FormControl<CatalogSort>('price', { nonNullable: true });

  protected readonly form = inject(NonNullableFormBuilder).group({
    categoryId: [''],
    makeId: [''],
    price: [{ min: 0, max: 0 } as Range],
    transmission: [''],
    seats: [''],
    drivetrain: [''],
    fuelType: [''],
  });

  protected readonly periodLabel = computed(() => {
    const period = this.period();
    if (!period) {
      return null;
    }
    const format = (moment: RentalMoments['pickup']) =>
      formatBusinessDate(toBusinessIso(moment)!, 'd MMM, HH:mm', this.locale);
    return this.transloco.translate('public.cars.period', {
      from: format(period.pickup),
      to: format(period.return),
    });
  });

  constructor() {
    // The form mirrors the URL: after navigation (and on the first load) it shows the applied filters.
    effect(() => {
      const criteria = this.criteria();
      const options = this.filters.value();
      const text = (value: number | string | null) => (value === null ? '' : String(value));
      this.form.setValue({
        categoryId: text(criteria.categoryId),
        makeId: text(criteria.makeId),
        price: {
          min: criteria.priceMin ?? options?.minDailyRate ?? 0,
          max: criteria.priceMax ?? options?.maxDailyRate ?? 0,
        },
        transmission: text(criteria.transmission),
        seats: text(criteria.seats),
        drivetrain: text(criteria.drivetrain),
        fuelType: text(criteria.fuelType),
      });
      this.sortControl.setValue(criteria.sort, { emitEvent: false });
    });
  }

  protected priceNote(car: CatalogCar): string | null {
    return car.quote
      ? this.transloco.translate('public.cars.totalFor', {
          days: car.quote.days,
          total: this.currency.transform(car.quote.totalPrice, 'PLN', 'symbol', '1.0-2'),
        })
      : null;
  }

  protected searchPeriod(period: RentalMoments): void {
    this.navigate({ pickup: period.pickup, return: period.return, page: 1 });
  }

  protected applyFilters(): void {
    const value = this.form.getRawValue();
    const number = (text: string) => (text === '' ? null : Number(text));
    const minRate = this.filters.value()?.minDailyRate;
    const maxRate = this.filters.value()?.maxDailyRate;
    const filters: CatalogFilterValues = {
      categoryId: number(value.categoryId),
      makeId: number(value.makeId),
      // An end of the slider left at the bound of the offer means "no limit" on that side.
      priceMin: minRate !== undefined && value.price.min > minRate ? value.price.min : null,
      priceMax: maxRate !== undefined && value.price.max < maxRate ? value.price.max : null,
      transmission: (value.transmission || null) as CatalogFilterValues['transmission'],
      seats: number(value.seats),
      drivetrain: (value.drivetrain || null) as CatalogFilterValues['drivetrain'],
      fuelType: (value.fuelType || null) as CatalogFilterValues['fuelType'],
    };
    this.navigate({ ...filters, page: 1 });
  }

  protected clearFilters(): void {
    this.navigate({ ...EMPTY_FILTERS, page: 1 });
  }

  protected changeSort(): void {
    this.navigate({ sort: this.sortControl.value, page: 1 });
  }

  protected changePage(page: number): void {
    this.navigate({ page });
  }

  private navigate(change: Partial<ReturnType<typeof this.criteria>>): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams({ ...this.criteria(), ...change }),
    });
  }
}
