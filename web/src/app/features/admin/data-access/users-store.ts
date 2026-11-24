import { computed, inject, Injectable, type Signal } from '@angular/core';
import { UsersService as UserExtrasService } from '@api/draft/users/users.service';
import { getUserCountsResource } from '@api/draft/users/users.resource';
import type { UserResponse } from '@api/generated/model';
import { UsersService } from '@api/generated/users/users.service';
import { listUsersResource } from '@api/generated/users/users.resource';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { toPageParams, type ListQuery } from '@shared/util/list/list-query';
import type { PageResult } from '@shared/util/paging/page';
import { firstValueFrom } from 'rxjs';
import type {
  AccountRole,
  NewStaffAccount,
  StaffRole,
  UserAccount,
  UserCounts,
  UserFilters,
} from '../models/admin';

function highestRole(roles: readonly string[]): AccountRole {
  return roles.includes('Admin') ? 'Admin' : roles.includes('Staff') ? 'Staff' : 'Customer';
}

function toUserAccount(dto: UserResponse): UserAccount {
  return {
    id: dto.id,
    fullName: `${dto.firstName} ${dto.lastName}`.trim(),
    email: dto.email,
    phoneNumber: dto.phoneNumber,
    role: highestRole(dto.roles),
    isLocked: dto.isLocked,
  };
}

/** Accounts and roles (`/api/admin/users`; counts and unlocking from the draft contract until CRS-113). */
@Injectable()
export class UsersStore {
  private readonly users = inject(UsersService);
  private readonly extras = inject(UserExtrasService);

  list(query: Signal<ListQuery<UserFilters>>): DataResource<PageResult<UserAccount>> {
    const params = computed(() => {
      const value = query();
      return {
        ...toPageParams(value),
        search: value.filters.search ?? undefined,
        role: value.filters.role ?? undefined,
      };
    });
    return mapResource(listUsersResource(params), (page) => ({
      ...page,
      items: page.items.map(toUserAccount),
    }));
  }

  counts(): DataResource<UserCounts> {
    return mapResource(getUserCountsResource(), (counts) => counts);
  }

  async create(account: NewStaffAccount): Promise<void> {
    await firstValueFrom(this.users.createStaffUser(account));
  }

  async changeRole(id: number, role: StaffRole): Promise<void> {
    await firstValueFrom(this.users.changeUserRole(id, { role }));
  }

  async lock(id: number): Promise<void> {
    await firstValueFrom(this.users.lockUser(id));
  }

  async unlock(id: number): Promise<void> {
    await firstValueFrom(this.extras.unlockUser(id));
  }
}
