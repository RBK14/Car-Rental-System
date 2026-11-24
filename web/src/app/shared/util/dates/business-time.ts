import { formatDate } from '@angular/common';
import { inject, LOCALE_ID, Pipe, type PipeTransform } from '@angular/core';

/** Time zone of the rental (one location in Wrocław); every date and time is shown in it (web/AGENTS.md). */
export const BUSINESS_TIME_ZONE = 'Europe/Warsaw';

/**
 * UTC offset of the business time zone at the given moment, as Angular's `formatDate` expects it (`+0100`,
 * `+0200`), so summer and winter time are right whatever the browser's zone.
 */
export function businessOffset(date: Date): string {
  const name =
    new Intl.DateTimeFormat('en-US', { timeZone: BUSINESS_TIME_ZONE, timeZoneName: 'longOffset' })
      .formatToParts(date)
      .find((part) => part.type === 'timeZoneName')?.value ?? 'GMT';
  const match = /GMT([+-])(\d{2}):(\d{2})/.exec(name);
  return match ? `${match[1]}${match[2]}${match[3]}` : '+0000';
}

/** Formats a moment in the business time zone with an Angular date format (`short`, `d MMM y, HH:mm`, …). */
export function formatBusinessDate(
  value: Date | string | number,
  format: string,
  locale: string,
): string {
  const date = value instanceof Date ? value : new Date(value);
  return formatDate(date, format, locale, businessOffset(date));
}

/**
 * Date and time in the business time zone: `{{ reservation.startAt | businessDate: 'd MMM y, HH:mm' }}`. Use it
 * instead of Angular's `date` pipe, which shows the browser's zone.
 */
@Pipe({ name: 'businessDate' })
export class BusinessDatePipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(value: Date | string | number | null | undefined, format = 'd MMM y, HH:mm'): string {
    return value === null || value === undefined || value === ''
      ? ''
      : formatBusinessDate(value, format, this.locale);
  }
}
