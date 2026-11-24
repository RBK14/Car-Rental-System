import { FormControl, FormGroup } from '@angular/forms';
import {
  fromBusinessIso,
  parseUrlMoment,
  rentalPeriodErrorKey,
  rentalPeriodValidator,
  toBusinessIso,
  toRentalPeriod,
  toUrlMoment,
} from './rental-period';

describe('rental period', () => {
  it('adds the winter and summer offset of Warsaw', () => {
    expect(toBusinessIso({ date: '2026-11-20', time: '10:00' })).toBe('2026-11-20T10:00:00+01:00');
    expect(toBusinessIso({ date: '2026-07-01', time: '23:30' })).toBe('2026-07-01T23:30:00+02:00');
  });

  it('uses the offset in force around the change of time', () => {
    // Summer time starts on 29 March 2026 at 02:00 (→ 03:00), winter time on 25 October at 03:00 (→ 02:00).
    expect(toBusinessIso({ date: '2026-03-29', time: '01:30' })).toBe('2026-03-29T01:30:00+01:00');
    expect(toBusinessIso({ date: '2026-03-29', time: '04:00' })).toBe('2026-03-29T04:00:00+02:00');
    expect(toBusinessIso({ date: '2026-10-25', time: '04:00' })).toBe('2026-10-25T04:00:00+01:00');
  });

  it('rejects malformed fields', () => {
    expect(toBusinessIso({ date: '', time: '10:00' })).toBeNull();
    expect(toBusinessIso({ date: '2026-13-40', time: '10:00' })).toBeNull();
    expect(
      toRentalPeriod({ pickupDate: '2026-11-20', pickupTime: '', returnDate: '', returnTime: '' }),
    ).toBeNull();
  });

  it('reads an API moment back in the business zone', () => {
    expect(fromBusinessIso('2026-11-20T23:30:00Z')).toEqual({ date: '2026-11-21', time: '00:30' });
    expect(fromBusinessIso('2026-07-01T08:00:00Z')).toEqual({ date: '2026-07-01', time: '10:00' });
  });

  it('round-trips the URL format and drops invalid values', () => {
    expect(parseUrlMoment('2026-11-20T10:00')).toEqual({ date: '2026-11-20', time: '10:00' });
    expect(toUrlMoment({ date: '2026-11-20', time: '10:00' })).toBe('2026-11-20T10:00');
    expect(parseUrlMoment('jutro')).toBeNull();
    expect(parseUrlMoment(null)).toBeNull();
  });

  describe('validator', () => {
    const now = () => new Date('2026-11-20T09:00:00Z');
    const group = (pickup: [string, string], ret: [string, string]) =>
      new FormGroup(
        {
          pickupDate: new FormControl(pickup[0]),
          pickupTime: new FormControl(pickup[1]),
          returnDate: new FormControl(ret[0]),
          returnTime: new FormControl(ret[1]),
        },
        { validators: rentalPeriodValidator(now) },
      );

    it('accepts a return after the pickup', () => {
      expect(group(['2026-11-20', '10:00'], ['2026-11-21', '10:00']).errors).toBeNull();
    });

    it('requires the return after the pickup (RB-02)', () => {
      const form = group(['2026-11-21', '10:00'], ['2026-11-21', '10:00']);
      expect(rentalPeriodErrorKey(form.errors)).toBe('ui.rentalPeriod.errors.order');
    });

    it('rejects a pickup in the past, in business time', () => {
      // 09:00 UTC is 10:00 in Warsaw.
      expect(group(['2026-11-20', '10:00'], ['2026-11-21', '10:00']).errors).toBeNull();
      const form = group(['2026-11-20', '09:59'], ['2026-11-21', '10:00']);
      expect(rentalPeriodErrorKey(form.errors)).toBe('ui.rentalPeriod.errors.past');
    });

    it('leaves incomplete periods to the required validators', () => {
      expect(group(['', ''], ['2026-11-21', '10:00']).errors).toBeNull();
    });
  });
});
