import { quote, rentalDays } from './pricing';

const at = (iso: string) => new Date(iso);

describe('mock pricing (RB-06)', () => {
  it('counts started 24-hour days', () => {
    expect(rentalDays(at('2026-12-01T10:00:00Z'), at('2026-12-02T10:00:00Z'))).toBe(1);
    expect(rentalDays(at('2026-12-01T10:00:00Z'), at('2026-12-02T10:01:00Z'))).toBe(2);
    expect(rentalDays(at('2026-12-01T10:00:00Z'), at('2026-12-04T09:00:00Z'))).toBe(3);
  });

  it('charges at least one day', () => {
    expect(rentalDays(at('2026-12-01T10:00:00Z'), at('2026-12-01T12:00:00Z'))).toBe(1);
  });

  it('multiplies the daily rate by the days', () => {
    expect(quote(199, at('2026-12-01T10:00:00Z'), at('2026-12-03T11:00:00Z'))).toEqual({
      days: 3,
      dailyRate: 199,
      totalPrice: 597,
    });
  });
});
