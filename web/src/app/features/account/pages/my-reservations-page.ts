import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, LOCALE_ID, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { ReservationCard } from '@shared/ui/reservation-card/reservation-card';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { ReservationStatus } from '@shared/ui/status/status';
import { Tab, Tabs } from '@shared/ui/tabs/tabs';
import { ToastService } from '@shared/ui/toast/toast';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { enumFilter, injectListQuery, type ListQueryConfig } from '@shared/util/list/list-query';
import { MyReservationsStore } from '../data-access/my-reservations-store';
import { GROUPS, type MyReservation, type ReservationGroup } from '../models/my-reservations';

const PAGE_SIZE = 10;

const LIST: ListQueryConfig<{ group: ReservationGroup | null }> = {
  filters: { group: enumFilter('grupa', GROUPS) },
  sorts: [],
  defaultSort: null,
  pageSize: PAGE_SIZE,
};

/**
 * "Moje rezerwacje" (Figma "10"): tabs Aktywne, Historia and Anulowane with counts in the URL, cards with the actions of
 * the status (pay while something is due, cancel before the car is issued) and paging.
 */
@Component({
  selector: 'app-my-reservations-page',
  imports: [
    Alert,
    Button,
    EmptyState,
    ErrorState,
    PageHeader,
    Pagination,
    ReservationCard,
    ReservationStatus,
    RouterLink,
    Skeleton,
    Tab,
    Tabs,
    TranslocoPipe,
  ],
  providers: [MyReservationsStore, CurrencyPipe],
  templateUrl: './my-reservations-page.html',
  styleUrl: './account-page.scss',
})
export class MyReservationsPage {
  private readonly store = inject(MyReservationsStore);
  private readonly transloco = inject(TranslocoService);
  private readonly currency = inject(CurrencyPipe);
  private readonly locale = inject(LOCALE_ID);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmDialog);

  private readonly list = injectListQuery(LIST);
  protected readonly query = this.list.query;
  protected readonly group = computed<ReservationGroup>(
    () => this.query().filters.group ?? 'active',
  );
  protected readonly groups = GROUPS;
  protected readonly paths = AppPaths;

  protected readonly reservations = this.store.list(this.group);
  protected readonly counts = this.store.counts();
  protected readonly page = computed(() => {
    const items = this.reservations.value() ?? [];
    const start = (this.query().page - 1) * PAGE_SIZE;
    return items.slice(start, start + PAGE_SIZE);
  });
  protected readonly cars = this.store.cars(
    computed(() => (this.reservations.value() ? this.page() : undefined)),
  );

  protected readonly busyId = signal<number | null>(null);
  protected readonly error = signal<string | null>(null);

  protected readonly setPage = this.list.setPage;

  protected changeTab(value: string | null): void {
    const group = GROUPS.find((item) => item === value) ?? null;
    this.list.setFilters({ group: group === 'active' ? null : group });
  }

  protected carName(reservation: MyReservation): string {
    return (
      this.cars.value()?.get(reservation.id)?.name ??
      this.transloco.translate('account.reservations.carPending')
    );
  }

  protected photo(reservation: MyReservation): string | null {
    return this.cars.value()?.get(reservation.id)?.photoUrl ?? null;
  }

  protected period(reservation: MyReservation): string {
    const format = (value: string) => formatBusinessDate(value, 'd.MM.y, HH:mm', this.locale);
    return `${format(reservation.startAt)} → ${format(reservation.endAt)}`;
  }

  protected note(reservation: MyReservation): string {
    const days = this.transloco.translate('account.reservations.days', {
      count: reservation.figures.days,
    });
    return reservation.figures.balance > 0
      ? `${days} · ${this.transloco.translate('account.reservations.due', {
          amount: this.currency.transform(reservation.figures.balance, 'PLN', 'symbol', '1.0-2'),
        })}`
      : `${days} · ${this.transloco.translate('account.reservations.paid')}`;
  }

  protected async cancel(reservation: MyReservation): Promise<void> {
    const confirmed = await this.confirm.open({
      title: this.transloco.translate('account.cancel.title', { number: reservation.number }),
      message: this.transloco.translate('account.cancel.message'),
      confirmLabel: this.transloco.translate('account.cancel.confirm'),
      cancelLabel: this.transloco.translate('account.cancel.keep'),
      tone: 'danger',
    });
    if (!confirmed) {
      return;
    }
    this.busyId.set(reservation.id);
    this.error.set(null);
    const result = await runAction(() => this.store.cancel(reservation.id), this.messages);
    this.busyId.set(null);
    if (result.ok) {
      this.toast.success(this.transloco.translate('account.cancel.done'));
    } else {
      this.error.set(result.message);
    }
    this.reservations.reload();
    this.counts.reload();
  }
}
