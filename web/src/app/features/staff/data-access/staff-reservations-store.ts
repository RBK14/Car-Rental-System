import { CurrencyPipe } from '@angular/common';
import { computed, inject, Injectable, LOCALE_ID, type Signal } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import type {
  ReplacementCarItem,
  ReservationConflictItem,
  StaffDashboardResponse,
  StaffDashboardSection,
  StaffReservationDetails as StaffReservationDetailsDto,
  StaffReservationHistoryItem,
  StaffReservationListItem,
} from '@api/generated/model';
import { getCarResource } from '@api/generated/cars/cars.resource';
import { ReservationsService } from '@api/generated/reservations/reservations.service';
import {
  countStaffReservationsResource,
  getStaffDashboardResource,
  getStaffReservationResource,
  listReplacementCarsResource,
  listStaffReservationsResource,
} from '@api/generated/reservations/reservations.resource';
import type { HistoryEntry } from '@shared/ui/reservation/reservation-history';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import { toBusinessIso } from '@shared/util/dates/rental-period';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { toPageParams, type ListQuery } from '@shared/util/list/list-query';
import type { FuelType } from '@shared/util/cars/car-enums';
import type { PageResult } from '@shared/util/paging/page';
import { staffActions } from '@shared/util/reservations/reservation-actions';
import { firstValueFrom } from 'rxjs';
import type {
  Dashboard,
  DashboardSection,
  ExtendInput,
  HandoverInput,
  ReplacementCar,
  ReservationConflict,
  ReservationCounts,
  ReservationFilters,
  StaffReservation,
  StaffReservationDetails,
} from '../models/reservations';

type ListItemDto = Pick<
  StaffReservationListItem,
  'id' | 'number' | 'status' | 'startAt' | 'endAt' | 'customer' | 'car'
> &
  Partial<StaffReservationListItem>;

export function toStaffReservation(dto: ListItemDto): StaffReservation {
  return {
    id: dto.id,
    number: dto.number,
    status: dto.status,
    startAt: dto.startAt,
    endAt: dto.endAt,
    totalPrice: dto.totalPrice ?? 0,
    penaltyAmount: dto.penaltyAmount ?? 0,
    balance: dto.balance ?? 0,
    createdAt: dto.createdAt ?? dto.startAt,
    customer: {
      id: dto.customer.id,
      fullName: `${dto.customer.firstName} ${dto.customer.lastName}`.trim(),
      email: dto.customer.email,
      phoneNumber: dto.customer.phoneNumber,
    },
    car: {
      id: dto.car.id,
      name: `${dto.car.make} ${dto.car.model}`,
      registrationNumber: dto.car.registrationNumber,
      category: dto.car.category,
      transmission: dto.car.transmission,
    },
  };
}

function toConflict(dto: ReservationConflictItem): ReservationConflict {
  return {
    reservation: toStaffReservation(dto),
    kind: dto.kind,
    blockingNumber: dto.blockingRental?.number ?? null,
    unavailableReason: dto.unavailableReason,
  };
}

function toSection(dto: StaffDashboardSection): DashboardSection {
  return { count: dto.count, items: dto.items.map(toStaffReservation) };
}

function toReplacementCar(dto: ReplacementCarItem): ReplacementCar {
  return {
    id: dto.id,
    name: `${dto.make} ${dto.model}`,
    registrationNumber: dto.registrationNumber,
    category: dto.category,
    transmission: dto.transmission,
    fuelType: dto.fuelType,
    seats: dto.seats,
    mileage: dto.mileage,
    photoUrl: dto.photoUrl,
  };
}

/** Next business date (`yyyy-MM-dd`), for an inclusive "to" day of the term filter. */
function nextDay(date: string): string {
  const next = new Date(`${date}T00:00:00Z`);
  next.setUTCDate(next.getUTCDate() + 1);
  return next.toISOString().slice(0, 10);
}

/**
 * Reservations for staff (`/api/staff/reservations`, `/api/staff/dashboard`; CRS-106, CRS-107, CRS-110, CRS-122):
 * lists, counts, details and the operations of the rental. After an operation the screen reloads its resources.
 */
@Injectable()
export class StaffReservationsStore {
  private readonly api = inject(ReservationsService);
  private readonly transloco = inject(TranslocoService);
  private readonly locale = inject(LOCALE_ID);
  private readonly currency = new CurrencyPipe(inject(LOCALE_ID), 'PLN');

  list(query: Signal<ListQuery<ReservationFilters>>): DataResource<PageResult<StaffReservation>> {
    const params = computed(() => {
      const value = query();
      return {
        ...toPageParams(value),
        ...this.searchParams(value.filters),
        status: value.filters.status ?? undefined,
      };
    });
    return mapResource(listStaffReservationsResource(params), (page) => ({
      ...page,
      items: page.items.map(toStaffReservation),
    }));
  }

  /** Counts per status with the same search and term as the list (tabs). */
  counts(filters: Signal<ReservationFilters | null>): DataResource<ReservationCounts> {
    const params = computed(() => {
      const value = filters();
      return value ? this.searchParams(value) : {};
    });
    return mapResource(countStaffReservationsResource(params), (counts) => ({
      all: counts.all,
      PendingPayment: counts.pendingPayment,
      Confirmed: counts.confirmed,
      CarIssued: counts.carIssued,
      LateReturn: counts.lateReturn,
      Completed: counts.completed,
      Cancelled: counts.cancelled,
      NoShow: counts.noShow,
      toIssue: counts.toIssue,
      toReturn: counts.toReturn,
    }));
  }

  details(id: Signal<number | undefined>): DataResource<StaffReservationDetails> {
    return mapResource(getStaffReservationResource(id), (dto) => this.toDetails(dto));
  }

  /** Free cars of the same category and gearbox for the term (RB-17, RB-27, RB-28). */
  replacementCars(id: Signal<number | undefined>): DataResource<readonly ReplacementCar[]> {
    return mapResource(listReplacementCarsResource(id), (cars) => cars.map(toReplacementCar));
  }

  /** "Today" is the server's business day (CRS-122); the lists are short (`limit`). */
  dashboard(limit = 5): DataResource<Dashboard> {
    return mapResource(
      getStaffDashboardResource(computed(() => ({ limit }))),
      (dto: StaffDashboardResponse) => ({
        pickups: toSection(dto.pickups),
        returns: toSection(dto.returns),
        activeRentals: toSection(dto.activeRentals),
        lateReturns: toSection(dto.attention.lateReturns),
        pendingPayments: toSection(dto.attention.pendingPayments),
        outstandingBalances: toSection(dto.attention.outstandingBalances),
        conflicts: {
          count: dto.attention.conflicts.count,
          items: dto.attention.conflicts.items.map(toConflict),
        },
        fleet: dto.fleet,
      }),
    );
  }

  /** Fuel of the reservation's car: the protocol asks for the fuel or the battery level (electric cars). */
  carFuelType(carId: Signal<number | undefined>): DataResource<FuelType> {
    return mapResource(getCarResource(carId), (car) => car.fuelType);
  }

  async updateNotes(id: number, notes: string): Promise<void> {
    await firstValueFrom(this.api.updateReservationNotes(id, { notes: notes.trim() || null }));
  }

  async cancel(id: number): Promise<void> {
    await firstValueFrom(this.api.cancelStaffReservation(id));
  }

  async issue(id: number, input: HandoverInput): Promise<void> {
    await firstValueFrom(this.api.issueCar(id, input));
  }

  async return(id: number, input: HandoverInput & { requiresService: boolean }): Promise<void> {
    await firstValueFrom(this.api.returnCar(id, input));
  }

  async markLate(id: number): Promise<void> {
    await firstValueFrom(this.api.markReservationLate(id));
  }

  async markNoShow(id: number): Promise<void> {
    await firstValueFrom(this.api.markReservationNoShow(id));
  }

  async replaceCar(id: number, carId: number): Promise<void> {
    await firstValueFrom(this.api.replaceReservationCar(id, { carId }));
  }

  async extend(id: number, input: ExtendInput): Promise<void> {
    await firstValueFrom(this.api.extendReservationTerm(id, input));
  }

  private searchParams(filters: ReservationFilters) {
    return {
      search: filters.search ?? undefined,
      from: filters.from
        ? (toBusinessIso({ date: filters.from, time: '00:00' }) ?? undefined)
        : undefined,
      to: filters.to
        ? (toBusinessIso({ date: nextDay(filters.to), time: '00:00' }) ?? undefined)
        : undefined,
    };
  }

  private toDetails(dto: StaffReservationDetailsDto): StaffReservationDetails {
    const base = toStaffReservation(dto);
    return {
      ...base,
      notes: dto.notes,
      car: { ...base.car, mileage: dto.car.mileage },
      figures: {
        dailyRate: dto.dailyRate,
        days: dto.days,
        totalPrice: dto.totalPrice,
        penaltyAmount: dto.penaltyAmount,
        penaltyReason: dto.penaltyReason,
        balance: dto.balance,
        payments: dto.payments,
      },
      handovers: dto.handoverProtocols.map((protocol) => ({
        id: protocol.id,
        kind: protocol.kind,
        occurredAt: protocol.occurredAt,
        mileage: protocol.mileage,
        energyLevel: protocol.energyLevel,
        note: protocol.note,
      })),
      history: dto.history.map((item) => this.toHistoryEntry(item)),
      actions: staffActions(dto.status),
    };
  }

  private toHistoryEntry(item: StaffReservationHistoryItem): HistoryEntry {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(`staff.reservationDetails.history.${key}`, params);
    const details: string[] = [];
    if (item.newEndAt) {
      details.push(
        t('newEnd', { date: formatBusinessDate(item.newEndAt, 'd MMM y, HH:mm', this.locale) }),
      );
    }
    if (item.penaltyAmount) {
      details.push(
        t('penalty', {
          amount: this.currency.transform(item.penaltyAmount, 'PLN', 'symbol', '1.2-2'),
          reason: item.penaltyReason ?? '',
        }),
      );
    }
    if (item.note) {
      details.push(item.note);
    }
    return {
      id: item.id,
      event: item.event,
      at: item.changedAt,
      detail: details.length ? details.join(' · ') : null,
    };
  }
}
