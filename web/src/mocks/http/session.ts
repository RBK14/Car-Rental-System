import { MOCK_CUSTOMER_ID, mockDb } from '../db/mock-db';
import type { UserRecord } from '../db/records';
import { MockSettingsKeys, readSetting } from './mock-http';

let signedInUserId: number | null = null;

/**
 * The user the mocked endpoints act for. With the auth domain mocked it is whoever signed in through the mock;
 * otherwise the backend owns the session and the mocks assume a fixed user (`mocks:user-id`, default: a customer).
 */
export function currentMockUser(): UserRecord | null {
  const id = signedInUserId ?? (Number(readSetting(MockSettingsKeys.userId)) || MOCK_CUSTOMER_ID);
  return mockDb().users.find((user) => user.id === id) ?? null;
}

export function signInMockUser(user: UserRecord): void {
  signedInUserId = user.id;
}

export function signOutMockUser(): void {
  signedInUserId = null;
}

export function hasSignedInMockUser(): boolean {
  return signedInUserId !== null;
}

let authMocked = false;

/** Set by the handler registry when the auth domain is mocked. */
export function setAuthMocked(value: boolean): void {
  authMocked = value;
  if (!value) {
    signedInUserId = null;
  }
}

/** The user of the request, or null when the mocked auth has nobody signed in (the endpoint answers 401). */
export function requestUser(): UserRecord | null {
  return authMocked && !hasSignedInMockUser() ? null : currentMockUser();
}
