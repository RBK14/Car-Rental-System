import { customerActions, isFinished, staffActions } from './reservation-actions';

describe('reservation actions', () => {
  it.each([
    ['PendingPayment', ['replaceCar', 'cancel']],
    ['Confirmed', ['issue', 'replaceCar', 'markNoShow', 'cancel']],
    ['CarIssued', ['return', 'markLate']],
    ['LateReturn', ['return', 'extend']],
    ['Completed', []],
    ['Cancelled', []],
    ['NoShow', []],
  ] as const)('gives staff the actions of %s', (status, actions) => {
    expect(staffActions(status)).toEqual(actions);
  });

  it.each([
    ['PendingPayment', 400, ['pay', 'cancel']],
    ['Confirmed', 0, ['cancel']],
    ['Confirmed', 50, ['pay', 'cancel']],
    ['CarIssued', 0, []],
    ['LateReturn', 150, ['pay']],
    ['Completed', 150, ['pay']],
    ['Completed', 0, []],
    ['Cancelled', 400, []],
    ['NoShow', 400, []],
  ] as const)(
    'gives the customer the actions of %s with balance %d',
    (status, balance, actions) => {
      expect(customerActions(status, balance)).toEqual(actions);
    },
  );

  it('knows the final statuses', () => {
    expect(isFinished('Completed')).toBe(true);
    expect(isFinished('NoShow')).toBe(true);
    expect(isFinished('LateReturn')).toBe(false);
  });
});
