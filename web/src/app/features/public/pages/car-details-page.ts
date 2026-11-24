import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, input, LOCALE_ID, numberAttribute } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Badge } from '@shared/ui/badge/badge';
import { BookingSummary, SummaryRow } from '@shared/ui/booking-summary/booking-summary';
import { Button } from '@shared/ui/button/button';
import { CarPhoto } from '@shared/ui/car-photo/car-photo';
import { CheckItem } from '@shared/ui/check-item/check-item';
import { SpecTile } from '@shared/ui/content/content';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { SPEC_ICONS } from '@shared/util/cars/car-enums';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import { toBusinessIso, type LocalMoment } from '@shared/util/dates/rental-period';
import { map } from 'rxjs';
import { CatalogStore } from '../data-access/catalog-store';
import {
  parseSearchCriteria,
  periodOf,
  periodQueryParams,
  toQueryParams,
} from '../data-access/search-criteria';
import type { RentalMoments } from '../models/catalog';
import { PeriodSearch } from '../ui/period-search';

/**
 * Car details with the price of the period (Figma "03 Szczegóły samochodu"). "Zarezerwuj" opens the booking with the
 * same period; a guest signs in first and comes back (authGuard).
 */
@Component({
  selector: 'app-car-details-page',
  imports: [
    Alert,
    Badge,
    BookingSummary,
    Button,
    CarPhoto,
    CheckItem,
    CurrencyPipe,
    EmptyState,
    ErrorState,
    Icon,
    PageHeader,
    PeriodSearch,
    RouterLink,
    Skeleton,
    SpecTile,
    SummaryRow,
    TranslocoPipe,
  ],
  templateUrl: './car-details-page.html',
  styleUrl: './car-details-page.scss',
})
export class CarDetailsPage {
  /** Route parameter `:id`. */
  readonly id = input(undefined, { transform: numberAttribute });

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);

  protected readonly paths = AppPaths;
  protected readonly icons = SPEC_ICONS;

  private readonly criteria = toSignal(this.route.queryParams.pipe(map(parseSearchCriteria)), {
    initialValue: parseSearchCriteria(this.route.snapshot.queryParams),
  });
  protected readonly period = computed(() => periodOf(this.criteria()));
  protected readonly periodParams = computed(() => {
    const period = this.period();
    return period ? periodQueryParams(period) : null;
  });

  private readonly carId = computed(() => {
    const id = this.id();
    return id !== undefined && Number.isSafeInteger(id) && id > 0 ? id : undefined;
  });
  protected readonly details = inject(CatalogStore).car(this.carId, this.period);

  protected readonly notFound = computed(
    () => this.carId() === undefined || this.details.errorStatus() === 404,
  );
  protected readonly periodError = computed(() =>
    this.details.errorStatus() === 400 ? this.details.errorCode() : null,
  );
  protected readonly failed = computed(
    () => this.details.error() !== null && !this.notFound() && this.periodError() === null,
  );

  protected format(moment: LocalMoment): string {
    return formatBusinessDate(toBusinessIso(moment)!, 'EEE, d MMM y · HH:mm', this.locale);
  }

  protected searchPeriod(period: RentalMoments): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams({ pickup: period.pickup, return: period.return }),
    });
  }
}
