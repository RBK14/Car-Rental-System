import type { LoginRequest, RegisterRequest } from '@api/generated/model';
import type { ProfileResponse, UpdateProfileRequest, UserCounts } from '@api/draft/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import type { UserRecord } from '../db/records';
import { mock, problem, validationProblem } from '../http/mock-http';
import { requestUser, signInMockUser, signOutMockUser } from '../http/session';

/** GET /api/auth/me with the phone number, as CRS-113 extends it. */
function toProfile(user: UserRecord): ProfileResponse {
  return {
    id: user.id,
    email: user.email,
    firstName: user.firstName,
    lastName: user.lastName,
    phoneNumber: user.phoneNumber,
    roles: user.roles,
  };
}

/**
 * Mock of the existing auth API, off by default (the backend has it). Turn it on to work without the backend:
 * `localStorage.setItem('mocks:domains', '{"auth":true}')`. Every mock user has the password `Haslo123!`.
 */
export const authHandlers = [
  mock('post', '/api/auth/login', async ({ request }) => {
    const body = (await request.json()) as LoginRequest;
    const user = mockDb().users.find(
      (item) => item.email.toLowerCase() === body.email?.toLowerCase(),
    );
    if (!user || user.password !== body.password) {
      return problem(401, 'Identity.InvalidCredentials');
    }
    if (user.isLocked) {
      return problem(401, 'Identity.AccountLocked');
    }
    signInMockUser(user);
    return HttpResponse.json(toProfile(user));
  }),

  mock('post', '/api/auth/register', async ({ request }) => {
    const body = (await request.json()) as RegisterRequest;
    const db = mockDb();
    if (!body.email || !body.password || !body.firstName || !body.lastName) {
      return validationProblem({ email: 'Identity.EmailRequired' });
    }
    if (db.users.some((user) => user.email.toLowerCase() === body.email.toLowerCase())) {
      return problem(409, 'Identity.EmailTaken');
    }
    const user: UserRecord = {
      id: db.nextId(),
      email: body.email,
      password: body.password,
      firstName: body.firstName,
      lastName: body.lastName,
      phoneNumber: body.phoneNumber,
      roles: ['Customer'],
      isLocked: false,
    };
    db.users.push(user);
    signInMockUser(user);
    return HttpResponse.json(toProfile(user), { status: 201 });
  }),

  mock('post', '/api/auth/logout', () => {
    signOutMockUser();
    return new HttpResponse(null, { status: 204 });
  }),

  mock('get', '/api/auth/me', () => {
    const user = requestUser();
    return user ? HttpResponse.json(toProfile(user)) : problem(401, 'Identity.Unauthorized');
  }),
];

/**
 * Endpoints CRS-113 adds next to the existing account API: profile update, user counts, unlocking. Mocked by
 * default; they act on the mock users, not on the accounts of the real backend.
 */
export const accountExtrasHandlers = [
  mock('put', '/api/auth/me', async ({ request }) => {
    const user = requestUser();
    if (!user) {
      return problem(401, 'Identity.Unauthorized');
    }
    const body = (await request.json()) as UpdateProfileRequest;
    const errors: Record<string, string> = {};
    if (!body.firstName?.trim()) {
      errors['firstName'] = 'Identity.FirstNameRequired';
    }
    if (!body.lastName?.trim()) {
      errors['lastName'] = 'Identity.LastNameRequired';
    }
    if (!/^\+?[\d\s-]{9,20}$/.test(body.phoneNumber ?? '')) {
      errors['phoneNumber'] = 'Identity.InvalidPhoneNumber';
    }
    if (Object.keys(errors).length > 0) {
      return validationProblem(errors);
    }
    user.firstName = body.firstName.trim();
    user.lastName = body.lastName.trim();
    user.phoneNumber = body.phoneNumber.trim();
    return HttpResponse.json(toProfile(user));
  }),

  mock('get', '/api/admin/users/counts', () => {
    const users = mockDb().users;
    const body: UserCounts = {
      all: users.length,
      staff: users.filter((user) => user.roles.includes('Staff')).length,
      admins: users.filter((user) => user.roles.includes('Admin')).length,
      locked: users.filter((user) => user.isLocked).length,
    };
    return HttpResponse.json(body);
  }),

  mock('post', '/api/admin/users/:id/unlock', ({ params }) => {
    const user = mockDb().users.find((item) => item.id === Number(params['id']));
    if (!user) {
      return problem(404, 'Identity.UserNotFound');
    }
    if (user.id === requestUser()?.id) {
      return problem(409, 'Identity.CannotModifyOwnAccount');
    }
    user.isLocked = false;
    return new HttpResponse(null, { status: 204 });
  }),
];
