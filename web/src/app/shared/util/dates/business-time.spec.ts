import { businessOffset, formatBusinessDate } from './business-time';

describe('business time', () => {
  it('uses the Warsaw offset of winter and summer time', () => {
    expect(businessOffset(new Date('2026-01-15T12:00:00Z'))).toBe('+0100');
    expect(businessOffset(new Date('2026-07-15T12:00:00Z'))).toBe('+0200');
  });

  it('formats a UTC moment in Warsaw time, whatever the browser zone', () => {
    expect(formatBusinessDate('2026-11-20T09:00:00Z', 'dd.MM.y, HH:mm', 'en-US')).toBe(
      '20.11.2026, 10:00',
    );
    expect(formatBusinessDate('2026-07-31T22:30:00Z', 'dd.MM.y, HH:mm', 'en-US')).toBe(
      '01.08.2026, 00:30',
    );
  });
});
