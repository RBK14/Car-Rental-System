/** Roles of the API. An administrator has every right of staff (RB-18, WN-05). */
export type Role = 'Customer' | 'Staff' | 'Admin';

const ROLES: readonly Role[] = ['Customer', 'Staff', 'Admin'];

/** The signed-in user as the application uses it. */
export interface CurrentUser {
  readonly id: number;
  readonly email: string;
  readonly firstName: string;
  readonly lastName: string;
  readonly fullName: string;
  /** Phone of the account; `GET /api/auth/me` returns it after CRS-113, until then it may be missing. */
  readonly phoneNumber: string | null;
  readonly roles: readonly Role[];
}

export function toCurrentUser(dto: {
  id: number;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string | null;
  roles: readonly string[];
}): CurrentUser {
  return {
    id: dto.id,
    email: dto.email,
    firstName: dto.firstName,
    lastName: dto.lastName,
    fullName: `${dto.firstName} ${dto.lastName}`.trim(),
    phoneNumber: dto.phoneNumber ?? null,
    roles: dto.roles.filter((role): role is Role => (ROLES as readonly string[]).includes(role)),
  };
}

/** Whether the roles allow what `role` may do; Admin includes Staff. */
export function rolesAllow(roles: readonly Role[], role: Role): boolean {
  return roles.includes(role) || (role === 'Staff' && roles.includes('Admin'));
}
