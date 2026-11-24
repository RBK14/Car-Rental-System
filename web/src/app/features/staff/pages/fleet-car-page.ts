import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormRecord,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { CarPhoto } from '@shared/ui/car-photo/car-photo';
import { Checkbox } from '@shared/ui/checkbox/checkbox';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { CarStatus } from '@shared/ui/status/status';
import { ToastService } from '@shared/ui/toast/toast';
import {
  DRIVETRAINS,
  FUEL_TYPES,
  TRANSMISSIONS,
  type Drivetrain,
  type FuelType,
  type Transmission,
} from '@shared/util/cars/car-enums';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { map, startWith } from 'rxjs';
import { FleetStore } from '../data-access/fleet-store';
import type { HasUnsavedChanges } from '../data-access/unsaved-changes-guard';
import {
  STORED_CAR_STATUSES,
  UNAVAILABLE_REASONS,
  type CarInput,
  type FleetCar,
  type StoredCarStatus,
} from '../models/fleet';

const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const PHOTO_MAX_BYTES = 5 * 1024 * 1024;
const OTHER_REASON = 'Other';

/**
 * Adding and editing a car (Figma "Pracownik 07 Zarządzanie flotą"): data with make → model and equipment from the
 * dictionaries, the photo, and the status with a reason for unavailability (RB-11). Upcoming reservations are shown
 * before the car is taken out of service; they then become conflicts for the staff (CRS-122).
 */
@Component({
  selector: 'app-fleet-car-page',
  imports: [
    Alert,
    BusinessDatePipe,
    Button,
    CarPhoto,
    CarStatus,
    Checkbox,
    EmptyState,
    ErrorState,
    FieldControl,
    FormField,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    Skeleton,
    TranslocoPipe,
  ],
  providers: [FleetStore],
  templateUrl: './fleet-car-page.html',
  styleUrl: './staff-page.scss',
})
export class FleetCarPage implements HasUnsavedChanges {
  /** Route parameter `:id`; none when adding a car. */
  readonly id = input(undefined, {
    transform: (value: unknown) => (value === undefined ? undefined : numberAttribute(value)),
  });

  private readonly store = inject(FleetStore);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly paths = PanelPaths;
  protected readonly transmissions = TRANSMISSIONS;
  protected readonly drivetrains = DRIVETRAINS;
  protected readonly fuelTypes = FUEL_TYPES;
  protected readonly statuses = STORED_CAR_STATUSES;
  protected readonly reasons = [...UNAVAILABLE_REASONS, OTHER_REASON];

  protected readonly isNew = computed(() => this.id() === undefined);
  protected readonly car = this.store.car(this.id);
  protected readonly upcoming = this.store.upcoming(this.id);
  protected readonly categories = this.store.categories();
  protected readonly makes = this.store.makes();
  protected readonly equipment = this.store.equipment();

  protected readonly form = this.fb.group({
    registrationNumber: ['', [Validators.required, Validators.maxLength(15)]],
    makeId: ['', Validators.required],
    modelId: ['', Validators.required],
    categoryId: ['', Validators.required],
    transmission: ['' as Transmission | '', Validators.required],
    drivetrain: ['' as Drivetrain | '', Validators.required],
    fuelType: ['' as FuelType | '', Validators.required],
    seats: [5, [Validators.required, Validators.min(1), Validators.max(9)]],
    mileage: [0, [Validators.required, Validators.min(0)]],
    equipmentIds: new FormRecord<FormControl<boolean>>({}),
  });

  private readonly makeId = toSignal(
    this.form.controls.makeId.valueChanges.pipe(
      startWith(this.form.controls.makeId.value),
      map((value) => (value ? Number(value) : null)),
    ),
    { initialValue: null },
  );
  protected readonly models = this.store.models(this.makeId);

  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly statusForm = this.fb.group({
    status: ['Available' as StoredCarStatus],
    reason: [''],
    otherReason: ['', Validators.maxLength(200)],
  });
  private readonly statusValue = toSignal(
    this.statusForm.valueChanges.pipe(map(() => this.statusForm.getRawValue())),
    { initialValue: this.statusForm.getRawValue() },
  );
  protected readonly needsReason = computed(() => this.statusValue().status === 'Unavailable');
  protected readonly otherReason = computed(
    () => this.needsReason() && this.statusValue().reason === OTHER_REASON,
  );
  /** Taking the car out of service affects its upcoming reservations (RB-11, CRS-122). */
  protected readonly warnUpcoming = computed(
    () => this.statusValue().status !== 'Available' && (this.upcoming.value()?.length ?? 0) > 0,
  );
  protected readonly changingStatus = signal(false);
  protected readonly statusError = signal<string | null>(null);

  protected readonly photo = signal<File | null>(null);
  protected readonly photoPreview = signal<string | null>(null);
  protected readonly photoError = signal<string | null>(null);
  protected readonly uploading = signal(false);

  private loadedCarId: number | null = null;

  constructor() {
    // A new make offers other models: the chosen model no longer fits.
    this.form.controls.makeId.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      if (!this.patching) {
        this.form.controls.modelId.setValue('');
      }
    });

    effect(() => {
      for (const item of this.equipment.value() ?? []) {
        if (!this.form.controls.equipmentIds.contains(String(item.id))) {
          this.form.controls.equipmentIds.addControl(
            String(item.id),
            new FormControl(false, { nonNullable: true }),
          );
        }
      }
      const car = this.car.value();
      if (car && this.equipment.value() && this.loadedCarId !== car.id) {
        this.loadedCarId = car.id;
        this.fill(car);
      }
    });
  }

  private patching = false;

  hasUnsavedChanges(): boolean {
    return this.form.dirty && !this.saving();
  }

  protected equipmentControl(id: number): FormControl<boolean> {
    return this.form.controls.equipmentIds.controls[String(id)]!;
  }

  protected reasonLabel(reason: string | null): string {
    if (!reason) {
      return '';
    }
    const key = `staff.fleet.reasons.${reason}`;
    const text = this.transloco.translate(key);
    return text === key ? reason : text;
  }

  protected async save(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.saving()) {
      return;
    }
    this.saving.set(true);
    this.formError.set(null);
    const input = this.toInput();
    const id = this.id();
    let createdId: number | null = null;
    const result = await runAction(
      async () => {
        if (id === undefined) {
          createdId = await this.store.create(input);
        } else {
          await this.store.update(id, input);
        }
      },
      this.messages,
      this.form,
    );
    this.saving.set(false);
    if (!result.ok) {
      this.formError.set(result.message);
      if (result.error?.status === 409 && result.error.code.endsWith('ConcurrentModification')) {
        this.reloadCar();
      }
      return;
    }
    this.form.markAsPristine();
    this.toast.success(
      this.transloco.translate(
        id === undefined ? 'staff.fleet.toast.created' : 'staff.fleet.toast.saved',
      ),
    );
    if (createdId !== null) {
      await this.router.navigate([PanelPaths.fleet, createdId]);
    } else {
      this.reloadCar();
    }
  }

  protected async changeStatus(): Promise<void> {
    const id = this.id();
    const { status, reason, otherReason } = this.statusForm.getRawValue();
    const text =
      status === 'Unavailable' ? (reason === OTHER_REASON ? otherReason.trim() : reason) : null;
    if (id === undefined || (status === 'Unavailable' && !text)) {
      this.statusError.set(this.messages.message('Fleet.UnavailableReasonRequired'));
      return;
    }
    this.changingStatus.set(true);
    this.statusError.set(null);
    const result = await runAction(() => this.store.changeStatus(id, status, text), this.messages);
    this.changingStatus.set(false);
    if (result.ok) {
      this.toast.success(this.transloco.translate('staff.fleet.toast.statusChanged'));
    } else {
      this.statusError.set(result.message);
    }
    this.reloadCar();
  }

  protected choosePhoto(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0] ?? null;
    this.photoError.set(null);
    this.photo.set(null);
    this.photoPreview.set(null);
    if (!file) {
      return;
    }
    // A convenience; the backend checks the type and size too.
    if (!PHOTO_TYPES.includes(file.type)) {
      this.photoError.set(this.messages.message('Fleet.UnsupportedPhotoType'));
      return;
    }
    if (file.size > PHOTO_MAX_BYTES) {
      this.photoError.set(this.messages.message('Fleet.PhotoTooLarge'));
      return;
    }
    this.photo.set(file);
    this.photoPreview.set(URL.createObjectURL(file));
  }

  protected async uploadPhoto(): Promise<void> {
    const id = this.id();
    const file = this.photo();
    if (id === undefined || !file) {
      return;
    }
    this.uploading.set(true);
    const result = await runAction(() => this.store.uploadPhoto(id, file), this.messages);
    this.uploading.set(false);
    if (result.ok) {
      this.toast.success(this.transloco.translate('staff.fleet.toast.photoUploaded'));
      this.photo.set(null);
      this.photoPreview.set(null);
      this.reloadCar();
    } else {
      this.photoError.set(result.message);
    }
  }

  private reloadCar(): void {
    this.loadedCarId = null;
    this.car.reload();
    this.upcoming.reload();
  }

  private fill(car: FleetCar): void {
    this.patching = true;
    const equipment: Record<string, boolean> = {};
    for (const key of Object.keys(this.form.controls.equipmentIds.controls)) {
      equipment[key] = car.equipmentIds.includes(Number(key));
    }
    this.form.reset({
      registrationNumber: car.registrationNumber,
      makeId: String(car.makeId),
      modelId: String(car.modelId),
      categoryId: String(car.categoryId),
      transmission: car.transmission,
      drivetrain: car.drivetrain,
      fuelType: car.fuelType,
      seats: car.seats,
      mileage: car.mileage,
      equipmentIds: equipment,
    });
    this.patching = false;
    const stored = (STORED_CAR_STATUSES as readonly string[]).includes(car.status)
      ? (car.status as StoredCarStatus)
      : 'Available';
    const known = (UNAVAILABLE_REASONS as readonly string[]).includes(car.unavailableReason ?? '');
    this.statusForm.reset({
      status: stored,
      reason: car.unavailableReason ? (known ? car.unavailableReason : OTHER_REASON) : '',
      otherReason: car.unavailableReason && !known ? car.unavailableReason : '',
    });
  }

  private toInput(): CarInput {
    const value = this.form.getRawValue();
    return {
      registrationNumber: value.registrationNumber.trim().toUpperCase(),
      modelId: Number(value.modelId),
      categoryId: Number(value.categoryId),
      transmission: value.transmission as Transmission,
      drivetrain: value.drivetrain as Drivetrain,
      fuelType: value.fuelType as FuelType,
      seats: Number(value.seats),
      mileage: Number(value.mileage),
      equipmentIds: Object.entries(value.equipmentIds)
        .filter(([, checked]) => checked)
        .map(([id]) => Number(id)),
    };
  }
}
