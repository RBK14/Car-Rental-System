import type {
  ChangeUserRoleRequest,
  CreateStaffUserRequest,
  UserResponse,
} from '@api/generated/model';
import { HttpResponse } from 'msw';
import { mockDb } from '../db/mock-db';
import type { UserRecord } from '../db/records';
import {
  includesText,
  mock,
  paginate,
  problem,
  sortBy,
  validationProblem,
} from '../http/mock-http';
import { requestUser } from '../http/session';

const STAFF_ROLES = ['Staff', 'Admin'] as const;

function toUserResponse(user: UserRecord): UserResponse {
  return {
    id: user.id,
    email: user.email,
    firstName: user.firstName,
    lastName: user.lastName,
    phoneNumber: user.phoneNumber,
    roles: [...user.roles],
    isLocked: user.isLocked,
  };
}

function findUser(id: unknown): UserRecord | undefined {
  return mockDb().users.find((user) => user.id === Number(id));
}

/** Accounts of the administrator panel, as in the backend (`/api/admin/users`). */
export const usersHandlers = [
  mock('get', '/api/admin/users', ({ request }) => {
    const url = new URL(request.url);
    const search = url.searchParams.get('search');
    const role = url.searchParams.get('role');
    const users = mockDb()
      .users.filter((user) => includesText([user.firstName, user.lastName, user.email], search))
      .filter((user) => !role || user.roles.includes(role as UserRecord['roles'][number]));
    const sorted = sortBy(
      users,
      url.searchParams.get('sort'),
      {
        lastName: (user) => user.lastName,
        firstName: (user) => user.firstName,
        email: (user) => user.email,
      },
      'lastName,firstName',
    );
    return HttpResponse.json(paginate(sorted.map(toUserResponse), url));
  }),

  mock('post', '/api/admin/users', async ({ request }) => {
    const body = (await request.json()) as CreateStaffUserRequest;
    const errors: Record<string, string> = {};
    if (!body.firstName?.trim()) {
      errors['firstName'] = 'Identity.FirstNameRequired';
    }
    if (!body.lastName?.trim()) {
      errors['lastName'] = 'Identity.LastNameRequired';
    }
    if (!/^\S+@\S+\.\S+$/.test(body.email ?? '')) {
      errors['email'] = 'Identity.InvalidEmail';
    }
    if (!/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,}$/.test(body.password ?? '')) {
      errors['password'] = 'Identity.PasswordTooWeak';
    }
    if (!(STAFF_ROLES as readonly string[]).includes(body.role)) {
      errors['role'] = 'Identity.InvalidStaffRole';
    }
    if (Object.keys(errors).length > 0) {
      return validationProblem(errors);
    }
    const db = mockDb();
    if (db.users.some((user) => user.email.toLowerCase() === body.email.toLowerCase())) {
      return problem(409, 'Identity.EmailTaken');
    }
    const user: UserRecord = {
      id: db.nextId(),
      email: body.email.trim(),
      password: body.password,
      firstName: body.firstName.trim(),
      lastName: body.lastName.trim(),
      phoneNumber: body.phoneNumber?.trim() || null,
      roles: [body.role as UserRecord['roles'][number]],
      isLocked: false,
    };
    db.users.push(user);
    return HttpResponse.json(toUserResponse(user), { status: 201 });
  }),

  mock('put', '/api/admin/users/:id/role', async ({ request, params }) => {
    const user = findUser(params['id']);
    if (!user) {
      return problem(404, 'Identity.UserNotFound');
    }
    const body = (await request.json()) as ChangeUserRoleRequest;
    if (!(STAFF_ROLES as readonly string[]).includes(body.role)) {
      return validationProblem({ role: 'Identity.InvalidStaffRole' });
    }
    if (user.id === requestUser()?.id) {
      return problem(409, 'Identity.CannotModifyOwnAccount');
    }
    if (!user.roles.some((role) => (STAFF_ROLES as readonly string[]).includes(role))) {
      return problem(409, 'Identity.NotStaffAccount');
    }
    user.roles = [body.role as UserRecord['roles'][number]];
    return HttpResponse.json(toUserResponse(user));
  }),

  mock('post', '/api/admin/users/:id/lock', ({ params }) => {
    const user = findUser(params['id']);
    if (!user) {
      return problem(404, 'Identity.UserNotFound');
    }
    if (user.id === requestUser()?.id) {
      return problem(409, 'Identity.CannotModifyOwnAccount');
    }
    user.isLocked = true;
    return new HttpResponse(null, { status: 204 });
  }),
];
