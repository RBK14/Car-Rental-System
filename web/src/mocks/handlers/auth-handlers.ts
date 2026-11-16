import type { CurrentUserResponse, LoginRequest, RegisterRequest } from '@api/generated/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import type { UserRecord } from '../db/records';
import { mock, problem, validationProblem } from '../http/mock-http';
import { requestUser, signInMockUser, signOutMockUser } from '../http/session';

function toCurrentUser(user: UserRecord): CurrentUserResponse {
  return {
    id: user.id,
    email: user.email,
    firstName: user.firstName,
    lastName: user.lastName,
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
    return HttpResponse.json(toCurrentUser(user));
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
    return HttpResponse.json(toCurrentUser(user), { status: 201 });
  }),

  mock('post', '/api/auth/logout', () => {
    signOutMockUser();
    return new HttpResponse(null, { status: 204 });
  }),

  mock('get', '/api/auth/me', () => {
    const user = requestUser();
    return user ? HttpResponse.json(toCurrentUser(user)) : problem(401, 'Identity.Unauthorized');
  }),
];
