import { CurrencyPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Badge } from '@shared/ui/badge/badge';
import { Button } from '@shared/ui/button/button';
import { MetricCard } from '@shared/ui/content/content';
import { Icon } from '@shared/ui/icon/icon';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Skeleton } from '@shared/ui/states/skeleton';
import { ErrorState } from '@shared/ui/states/states';
import { ReservationStatus } from '@shared/ui/status/status';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { StaffReservationsStore } from '../data-access/staff-reservations-store';

/**
 * Dashboard of the panel (Figma "Pracownik 01"): today's pickups and returns, active rentals, the fleet, and what needs
 * attention: late returns, conflicts (RB-27), pending payments and unpaid balances (RB-30). "Today" is the server's
 * business day (CRS-122); the data is read on entry and with "Odśwież", without polling.
 */
@Component({
  selector: 'app-dashboard-page',
  imports: [
    Badge,
    BusinessDatePipe,
    Button,
    CurrencyPipe,
    Icon,
    MetricCard,
    PageHeader,
    ReservationStatus,
    RouterLink,
    Skeleton,
    ErrorState,
    TranslocoPipe,
  ],
  providers: [StaffReservationsStore],
  templateUrl: './dashboard-page.html',
  styleUrl: './panel-page.scss',
})
export class DashboardPage {
  protected readonly dashboard = inject(StaffReservationsStore).dashboard();
  protected readonly paths = PanelPaths;
}
