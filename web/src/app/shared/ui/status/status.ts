import { Component, computed, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Badge, type BadgeTone } from '../badge/badge';

/** Reservation statuses of the API (shared/ui does not import the API, so the names are repeated here). */
export type ReservationStatusName =
  | 'PendingPayment'
  | 'Confirmed'
  | 'CarIssued'
  | 'LateReturn'
  | 'Completed'
  | 'Cancelled'
  | 'NoShow';

/** Status of a car: stored (Available, Unavailable, Retired) or derived from reservations (CRS-111). */
export type CarStatusName =
  'Available' | 'Reserved' | 'Rented' | 'LateReturn' | 'Unavailable' | 'Retired';

export const RESERVATION_STATUS_TONES: Readonly<Record<ReservationStatusName, BadgeTone>> = {
  PendingPayment: 'warning',
  Confirmed: 'success',
  CarIssued: 'info',
  LateReturn: 'danger',
  Completed: 'neutral',
  Cancelled: 'neutral',
  NoShow: 'violet',
};

export const CAR_STATUS_TONES: Readonly<Record<CarStatusName, BadgeTone>> = {
  Available: 'success',
  Reserved: 'violet',
  Rented: 'info',
  LateReturn: 'danger',
  Unavailable: 'warning',
  Retired: 'neutral',
};

/** Badge of a reservation status; the label comes from `enums.ReservationStatus`. */
@Component({
  selector: 'app-reservation-status',
  imports: [Badge, TranslocoPipe],
  template: `<app-badge [tone]="tone()">{{
    'enums.ReservationStatus.' + status() | transloco
  }}</app-badge>`,
})
export class ReservationStatus {
  readonly status = input.required<ReservationStatusName>();
  protected readonly tone = computed(() => RESERVATION_STATUS_TONES[this.status()]);
}

/** Badge of a car status; the label comes from `enums.CarStatus`. */
@Component({
  selector: 'app-car-status',
  imports: [Badge, TranslocoPipe],
  template: `<app-badge [tone]="tone()">{{
    'enums.CarStatus.' + status() | transloco
  }}</app-badge>`,
})
export class CarStatus {
  readonly status = input.required<CarStatusName>();
  protected readonly tone = computed(() => CAR_STATUS_TONES[this.status()]);
}
