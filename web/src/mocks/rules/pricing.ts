const HOUR_MS = 60 * 60 * 1000;

/** Started 24-hour days of a rental, at least one (RB-06). */
export function rentalDays(startAt: Date, endAt: Date): number {
  const hours = (endAt.getTime() - startAt.getTime()) / HOUR_MS;
  return Math.max(1, Math.ceil(hours / 24));
}

/** Price of a rental: daily rate times started days (RB-06). */
export function quote(dailyRate: number, startAt: Date, endAt: Date) {
  const days = rentalDays(startAt, endAt);
  return { days, dailyRate, totalPrice: round(dailyRate * days) };
}

function round(amount: number): number {
  return Math.round(amount * 100) / 100;
}
