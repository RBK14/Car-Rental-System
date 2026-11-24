/** Roles of accounts as the administrator sees them; an account shows its highest role. */
export type AccountRole = 'Customer' | 'Staff' | 'Admin';

/** Roles an administrator gives to employee accounts (RB-18). */
export const STAFF_ROLES = ['Staff', 'Admin'] as const;
export type StaffRole = (typeof STAFF_ROLES)[number];

export interface UserAccount {
  readonly id: number;
  readonly fullName: string;
  readonly email: string;
  readonly phoneNumber: string | null;
  readonly role: AccountRole;
  readonly isLocked: boolean;
}

/** Tabs of the user list: a role, or all accounts. */
export const USER_TABS = ['all', 'Staff', 'Admin', 'Customer'] as const;
export type UserTab = (typeof USER_TABS)[number];

export interface UserFilters {
  readonly search: string | null;
  readonly role: Exclude<UserTab, 'all'> | null;
}

export interface UserCounts {
  readonly all: number;
  readonly staff: number;
  readonly admins: number;
  readonly locked: number;
}

export interface NewStaffAccount {
  readonly firstName: string;
  readonly lastName: string;
  readonly email: string;
  readonly phoneNumber: string | null;
  readonly role: StaffRole;
  readonly password: string;
}

export interface Category {
  readonly id: number;
  readonly name: string;
  readonly dailyRate: number;
  readonly carCount: number;
}

/** Price of a period computed by the backend (RB-06). */
export interface PriceQuote {
  readonly dailyRate: number;
  readonly days: number;
  readonly totalPrice: number;
}

/** An item of a fleet dictionary with the number of its uses (models of a make, cars of a model or equipment). */
export interface DictionaryItem {
  readonly id: number;
  readonly name: string;
  readonly usage: number;
}

export type DictionaryKind = 'makes' | 'models' | 'equipment';
