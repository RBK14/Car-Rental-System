import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { DialogBody, DialogFooter, DialogHeader } from '@shared/ui/dialog/dialog';
import { Skeleton } from '@shared/ui/states/skeleton';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { StaffReservationsStore } from '../data-access/staff-reservations-store';

export interface ReplaceCarData {
  readonly reservationId: number;
  readonly number: string;
}

/**
 * Replacing the car of a reservation before it is issued (RB-17, RB-27): free cars of the same category and gearbox,
 * at the same price (RB-28). Without a replacement the reservation can only be cancelled.
 */
@Component({
  selector: 'app-replace-car-dialog',
  imports: [
    Alert,
    Button,
    DecimalPipe,
    DialogBody,
    DialogFooter,
    DialogHeader,
    Skeleton,
    TranslocoPipe,
  ],
  template: `
    <app-dialog-header
      [title]="'staff.replaceCar.title' | transloco: { number: data.number }"
      [subtitle]="'staff.replaceCar.subtitle' | transloco"
      titleId="replace-car-title"
    />
    <app-dialog-body>
      @if (error(); as message) {
        <app-alert tone="danger">{{ message }}</app-alert>
      }
      @if (cars.error()) {
        <app-alert tone="danger">{{ 'staff.replaceCar.loadError' | transloco }}</app-alert>
      } @else if (cars.value(); as items) {
        @if (items.length) {
          <fieldset class="cars">
            <legend class="visually-hidden">{{ 'staff.replaceCar.choose' | transloco }}</legend>
            @for (car of items; track car.id) {
              <label class="car" [class.car--selected]="selected() === car.id">
                <input
                  type="radio"
                  name="replacement"
                  [value]="car.id"
                  (change)="selected.set(car.id)"
                />
                <span class="car__text">
                  <span class="car__name">{{ car.name }} · {{ car.registrationNumber }}</span>
                  <span class="car__meta">
                    {{ car.category }} ·
                    {{ 'enums.Transmission.' + car.transmission | transloco }} ·
                    {{ 'enums.FuelType.' + car.fuelType | transloco }} ·
                    {{ car.mileage | number }} km
                  </span>
                </span>
              </label>
            }
          </fieldset>
        } @else {
          <app-alert tone="warning" [title]="'staff.replaceCar.noneTitle' | transloco">
            {{ 'staff.replaceCar.noneBody' | transloco }}
          </app-alert>
        }
      } @else {
        <app-skeleton height="56px" />
        <app-skeleton height="56px" />
      }
    </app-dialog-body>
    <app-dialog-footer>
      <button app-button variant="secondary" type="button" (click)="ref.close(false)">
        {{ 'common.cancel' | transloco }}
      </button>
      <button
        app-button
        type="button"
        [disabled]="selected() === null"
        [loading]="saving()"
        (click)="confirm()"
      >
        {{ 'staff.replaceCar.confirm' | transloco }}
      </button>
    </app-dialog-footer>
  `,
  styles: `
    .cars {
      display: flex;
      flex-direction: column;
      gap: var(--space-8);
      border: none;
    }

    .car {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      padding: var(--space-12) var(--space-16);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-md);
      cursor: pointer;
    }

    .car--selected {
      border-color: var(--color-border-brand);
      background: var(--color-bg-brand-subtle);
    }

    .car__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }

    .car__name {
      font: var(--font-body-md-semibold);
    }

    .car__meta {
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }
  `,
})
export class ReplaceCarDialog {
  protected readonly data = inject<ReplaceCarData>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
  private readonly store = inject(StaffReservationsStore);
  private readonly messages = inject(ErrorMessages);

  protected readonly cars = this.store.replacementCars(signal(this.data.reservationId));
  protected readonly selected = signal<number | null>(null);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async confirm(): Promise<void> {
    const carId = this.selected();
    if (carId === null) {
      return;
    }
    this.saving.set(true);
    const result = await runAction(
      () => this.store.replaceCar(this.data.reservationId, carId),
      this.messages,
    );
    this.saving.set(false);
    if (result.ok) {
      this.ref.close(true);
    } else {
      this.error.set(result.message);
      this.cars.reload();
    }
  }
}
