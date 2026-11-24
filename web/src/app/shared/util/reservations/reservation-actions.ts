/** Reservation statuses of the API (RB-08). */
export type ReservationStatusValue =
  | 'PendingPayment'
  | 'Confirmed'
  | 'CarIssued'
  | 'LateReturn'
  | 'Completed'
  | 'Cancelled'
  | 'NoShow';

export type StaffReservationAction =
  'issue' | 'return' | 'markLate' | 'markNoShow' | 'cancel' | 'replaceCar' | 'extend';

export type CustomerReservationAction = 'pay' | 'cancel';

/**
 * Actions staff may try in a status, from the state machine of the reservation (Notion decision: no `allowedActions`
 * in the API). The map only chooses the buttons; the backend decides, also on time conditions such as "one hour after
 * the pickup" (RB-16) or "after the return date", and answers 409 (`Reservations.Cannot*`, `ReturnNotYetDue`,
 * `NoShowTooEarly`), after which the screen shows the message and reloads.
 */
const STAFF_ACTIONS: Readonly<Record<ReservationStatusValue, readonly StaffReservationAction[]>> = {
  // Cancelling before the car is issued (RB-22); replacing the car before it is issued (RB-17, RB-27, RB-28).
  PendingPayment: ['replaceCar', 'cancel'],
  // Issue (RB-09, RB-26), no-show at the earliest an hour after the pickup (RB-16).
  Confirmed: ['issue', 'replaceCar', 'markNoShow', 'cancel'],
  // Return (RB-10); late return after the return date (RB-31).
  CarIssued: ['return', 'markLate'],
  // A late rental is returned or extended with an optional penalty (RB-17, RB-31).
  LateReturn: ['return', 'extend'],
  Completed: [],
  Cancelled: [],
  NoShow: [],
};

const CUSTOMER_CANCELLABLE: readonly ReservationStatusValue[] = ['PendingPayment', 'Confirmed'];
/** Statuses in which a balance can be paid: the first payment and top-ups after a penalty (RB-20, RB-29, RB-30). */
const CUSTOMER_PAYABLE: readonly ReservationStatusValue[] = [
  'PendingPayment',
  'Confirmed',
  'CarIssued',
  'LateReturn',
  'Completed',
];

export function staffActions(status: ReservationStatusValue): readonly StaffReservationAction[] {
  return STAFF_ACTIONS[status];
}

/** "Zapłać" while something is due, "Anuluj" before the car is issued (RB-22, RB-23). */
export function customerActions(
  status: ReservationStatusValue,
  balance: number,
): readonly CustomerReservationAction[] {
  const actions: CustomerReservationAction[] = [];
  if (balance > 0 && CUSTOMER_PAYABLE.includes(status)) {
    actions.push('pay');
  }
  if (CUSTOMER_CANCELLABLE.includes(status)) {
    actions.push('cancel');
  }
  return actions;
}

/** Whether the reservation is over (no more actions of staff or the customer, apart from paying a balance). */
export function isFinished(status: ReservationStatusValue): boolean {
  return status === 'Completed' || status === 'Cancelled' || status === 'NoShow';
}
