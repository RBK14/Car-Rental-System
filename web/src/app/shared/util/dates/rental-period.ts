import type { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { businessOffset, formatBusinessDate } from './business-time';

/**
 * A moment as the user enters it: a date (`yyyy-MM-dd`) and a time (`HH:mm`) of a native `date` and `time` input, in
 * the business time zone (Europe/Warsaw), whatever the browser's zone.
 */
export interface LocalMoment {
  readonly date: string;
  readonly time: string;
}

/** Rental period as the form holds it. */
export interface RentalPeriodValue {
  readonly pickupDate: string;
  readonly pickupTime: string;
  readonly returnDate: string;
  readonly returnTime: string;
}

/** Rental period as the API takes it: ISO 8601 moments with the offset of the business time zone. */
export interface RentalPeriod {
  readonly from: string;
  readonly to: string;
}

const DATE = /^\d{4}-\d{2}-\d{2}$/;
const TIME = /^\d{2}:\d{2}$/;
/** A moment in the URL: business date and time without an offset (`2026-11-20T10:00`), readable in the address bar. */
const URL_MOMENT = /^(\d{4}-\d{2}-\d{2})T(\d{2}:\d{2})$/;

function formatOffset(offset: string): string {
  return `${offset.slice(0, 3)}:${offset.slice(3)}`;
}

function offsetMinutes(offset: string): number {
  const sign = offset.startsWith('-') ? -1 : 1;
  return sign * (Number(offset.slice(1, 3)) * 60 + Number(offset.slice(3, 5)));
}

/**
 * The ISO moment (`2026-11-20T10:00:00+01:00`) of a business date and time, or null when they are not valid. The
 * offset is the one in force at that moment, so summer and winter time are right.
 */
export function toBusinessIso(moment: LocalMoment): string | null {
  if (!DATE.test(moment.date) || !TIME.test(moment.time)) {
    return null;
  }
  const naive = new Date(`${moment.date}T${moment.time}:00Z`);
  if (Number.isNaN(naive.getTime())) {
    return null;
  }
  // The offset depends on the moment itself; a second pass settles it around the change of time.
  let offset = businessOffset(naive);
  offset = businessOffset(new Date(naive.getTime() - offsetMinutes(offset) * 60_000));
  return `${moment.date}T${moment.time}:00${formatOffset(offset)}`;
}

/** Business date and time of an API moment, for the form fields. */
export function fromBusinessIso(value: string | Date, locale = 'pl'): LocalMoment {
  return {
    date: formatBusinessDate(value, 'yyyy-MM-dd', locale),
    time: formatBusinessDate(value, 'HH:mm', locale),
  };
}

/** Moment of the URL (`2026-11-20T10:00`) → form fields; null when missing or malformed. */
export function parseUrlMoment(value: string | null | undefined): LocalMoment | null {
  const match = value ? URL_MOMENT.exec(value) : null;
  return match && toBusinessIso({ date: match[1]!, time: match[2]! })
    ? { date: match[1]!, time: match[2]! }
    : null;
}

export function toUrlMoment(moment: LocalMoment): string {
  return `${moment.date}T${moment.time}`;
}

/** The API period of the form value, or null when a field is missing or malformed. */
export function toRentalPeriod(value: RentalPeriodValue): RentalPeriod | null {
  const from = toBusinessIso({ date: value.pickupDate, time: value.pickupTime });
  const to = toBusinessIso({ date: value.returnDate, time: value.returnTime });
  return from && to ? { from, to } : null;
}

/** The calendar date (`yyyy-MM-dd`) `days` after the given one. */
function addDays(date: string, days: number): string {
  const day = new Date(`${date}T00:00:00Z`);
  day.setUTCDate(day.getUTCDate() + days);
  return day.toISOString().slice(0, 10);
}

/**
 * The period the search starts with: pickup today at the next full hour (business time), return a day later at the
 * same hour. After 23:00 the pickup is at midnight, so tomorrow.
 */
export function defaultRentalPeriod(now: Date = new Date()): RentalPeriodValue {
  const today = fromBusinessIso(now);
  const nextHour = Number(today.time.slice(0, 2)) + 1;
  const pickupDate = nextHour < 24 ? today.date : addDays(today.date, 1);
  const time = `${String(nextHour % 24).padStart(2, '0')}:00`;
  return {
    pickupDate,
    pickupTime: time,
    returnDate: addDays(pickupDate, 1),
    returnTime: time,
  };
}

/** Errors of {@link rentalPeriodValidator}, with texts under `ui.rentalPeriod.errors`. */
export const RentalPeriodErrors = {
  order: 'rentalPeriodOrder',
  past: 'rentalPeriodPast',
} as const;

/**
 * Validator of a form group with the fields of {@link RentalPeriodValue}: the return is after the pickup (RB-02) and
 * the pickup is not in the past. A convenience: the backend checks the period too (`Catalog.InvalidDateRange`,
 * `Reservations.StartInPast`).
 */
export function rentalPeriodValidator(now: () => Date = () => new Date()): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const period = toRentalPeriod(group.value as RentalPeriodValue);
    if (!period) {
      return null;
    }
    const from = new Date(period.from);
    if (new Date(period.to) <= from) {
      return { [RentalPeriodErrors.order]: true };
    }
    // Minute precision: the time field has no seconds, so "now" rounded down is still allowed.
    if (from.getTime() < Math.floor(now().getTime() / 60_000) * 60_000) {
      return { [RentalPeriodErrors.past]: true };
    }
    return null;
  };
}

/** Text key of the first period error of a group, or null. */
export function rentalPeriodErrorKey(errors: ValidationErrors | null): string | null {
  if (errors?.[RentalPeriodErrors.order]) {
    return 'ui.rentalPeriod.errors.order';
  }
  if (errors?.[RentalPeriodErrors.past]) {
    return 'ui.rentalPeriod.errors.past';
  }
  return null;
}
