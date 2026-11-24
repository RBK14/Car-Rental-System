import { inject, Pipe, type PipeTransform } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import type { CarSpec } from '@shared/ui/car-card/car-card';
import { SPEC_ICONS } from '@shared/util/cars/car-enums';
import type { CatalogCar } from '../models/catalog';

/** Specs of a car card: seats, gearbox and fuel, as texts (`{{ car | carSpecs }}`). */
@Pipe({ name: 'carSpecs' })
export class CarSpecsPipe implements PipeTransform {
  private readonly transloco = inject(TranslocoService);

  transform(car: CatalogCar): readonly CarSpec[] {
    const t = (key: string, params?: Record<string, unknown>) =>
      this.transloco.translate(key, params);
    return [
      { icon: SPEC_ICONS.seats, label: t('common.seatsCount', { count: car.seats }) },
      { icon: SPEC_ICONS.transmission, label: t(`enums.Transmission.${car.transmission}`) },
      { icon: SPEC_ICONS.fuelType, label: t(`enums.FuelType.${car.fuelType}`) },
    ];
  }
}
