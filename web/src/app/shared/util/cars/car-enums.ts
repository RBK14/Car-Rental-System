import type { IconName } from '../../ui/icon/icon-name';

/** Car attributes of the API, in the order the filters and forms list them; texts under `enums.<Type>.<value>`. */
export const TRANSMISSIONS = ['Manual', 'Automatic'] as const;
export const DRIVETRAINS = ['Fwd', 'Rwd', 'Awd'] as const;
export const FUEL_TYPES = ['Petrol', 'Diesel', 'Hybrid', 'Electric'] as const;

export type Transmission = (typeof TRANSMISSIONS)[number];
export type Drivetrain = (typeof DRIVETRAINS)[number];
export type FuelType = (typeof FUEL_TYPES)[number];

export function isTransmission(value: unknown): value is Transmission {
  return (TRANSMISSIONS as readonly unknown[]).includes(value);
}

export function isDrivetrain(value: unknown): value is Drivetrain {
  return (DRIVETRAINS as readonly unknown[]).includes(value);
}

export function isFuelType(value: unknown): value is FuelType {
  return (FUEL_TYPES as readonly unknown[]).includes(value);
}

/** Icons of the car specs, as in the design. */
export const SPEC_ICONS = {
  seats: 'users',
  transmission: 'gearbox',
  drivetrain: 'drive',
  fuelType: 'fuel',
} as const satisfies Record<string, IconName>;
