import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { AuthStore } from '@core/auth/auth-store';
import { Alert } from '@shared/ui/alert/alert';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Badge, type BadgeTone } from '@shared/ui/badge/badge';
import { Button } from '@shared/ui/button/button';
import {
  CellDef,
  CellStack,
  DataTable,
  type DataTableColumn,
} from '@shared/ui/data-table/data-table';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { ErrorState } from '@shared/ui/states/states';
import { Tab, Tabs } from '@shared/ui/tabs/tabs';
import { ToastService } from '@shared/ui/toast/toast';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import {
  enumFilter,
  injectListQuery,
  textFilter,
  type ListQueryConfig,
} from '@shared/util/list/list-query';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { UsersStore } from '../data-access/users-store';
import {
  STAFF_ROLES,
  USER_TABS,
  type AccountRole,
  type StaffRole,
  type UserAccount,
  type UserFilters,
  type UserTab,
} from '../models/admin';

const LIST: ListQueryConfig<UserFilters> = {
  filters: {
    search: textFilter('szukaj'),
    role: enumFilter('rola', ['Staff', 'Admin', 'Customer'] as const),
  },
  sorts: ['lastName', 'firstName', 'email'],
  defaultSort: { field: 'lastName', direction: 'asc' },
};

const ROLE_TONES: Record<AccountRole, BadgeTone> = {
  Customer: 'neutral',
  Staff: 'info',
  Admin: 'violet',
};

/**
 * Users and roles (Figma "Administrator 03"): accounts with tabs by role, a new employee account, role changes and
 * locking with confirmation. The administrator cannot change their own account (`Identity.CannotModifyOwnAccount`).
 */
@Component({
  selector: 'app-users-page',
  imports: [
    Alert,
    Avatar,
    Badge,
    Button,
    CellDef,
    CellStack,
    DataTable,
    ErrorState,
    FieldControl,
    FormField,
    PageHeader,
    Pagination,
    ReactiveFormsModule,
    Tab,
    Tabs,
    TranslocoPipe,
  ],
  providers: [UsersStore],
  templateUrl: './users-page.html',
  styleUrl: './admin-page.scss',
})
export class UsersPage {
  private readonly store = inject(UsersStore);
  private readonly auth = inject(AuthStore);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmDialog);

  private readonly list = injectListQuery(LIST);
  protected readonly query = this.list.query;
  protected readonly users = this.store.list(this.query);
  protected readonly counts = this.store.counts();

  protected readonly tabs = USER_TABS;
  protected readonly staffRoles = STAFF_ROLES;
  protected readonly tab = computed<UserTab>(() => this.query().filters.role ?? 'all');
  protected readonly tabCounts = computed<Record<UserTab, number | null>>(() => {
    const counts = this.counts.value();
    return {
      all: counts?.all ?? null,
      Staff: counts?.staff ?? null,
      Admin: counts?.admins ?? null,
      Customer: null,
    };
  });

  protected readonly columns = computed<readonly DataTableColumn[]>(() => {
    const t = (key: string) => this.transloco.translate(`admin.users.table.${key}`);
    return [
      { key: 'lastName', label: t('user'), sortable: true },
      { key: 'phoneNumber', label: t('phone') },
      { key: 'role', label: t('role') },
      { key: 'status', label: t('status') },
      { key: 'actions', label: t('actions'), hideLabel: true, align: 'end' },
    ];
  });

  protected readonly search = new FormControl(this.query().filters.search ?? '', {
    nonNullable: true,
  });

  protected readonly busyId = signal<number | null>(null);
  protected readonly actionError = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: [''],
    role: ['Staff' as StaffRole, Validators.required],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });
  protected readonly creating = signal(false);
  protected readonly createError = signal<string | null>(null);

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe((search) => this.list.setFilters({ search: search.trim() || null }));
  }

  protected changeTab(tab: string | null): void {
    const role = tab === 'Staff' || tab === 'Admin' || tab === 'Customer' ? tab : null;
    this.list.setFilters({ role });
  }

  protected setSort = this.list.setSort;
  protected setPage = this.list.setPage;

  protected roleTone(role: AccountRole): BadgeTone {
    return ROLE_TONES[role];
  }

  protected isSelf(user: UserAccount): boolean {
    return user.id === this.auth.user()?.id;
  }

  protected async changeRole(user: UserAccount, role: StaffRole): Promise<void> {
    await this.act(
      user,
      () => this.store.changeRole(user.id, role),
      'admin.users.toast.roleChanged',
    );
  }

  protected async lock(user: UserAccount): Promise<void> {
    const confirmed = await this.confirm.open({
      title: this.transloco.translate('admin.users.lockDialog.title', { name: user.fullName }),
      message: this.transloco.translate('admin.users.lockDialog.message'),
      confirmLabel: this.transloco.translate('admin.users.lockDialog.confirm'),
      tone: 'danger',
    });
    if (confirmed) {
      await this.act(user, () => this.store.lock(user.id), 'admin.users.toast.locked');
    }
  }

  protected async unlock(user: UserAccount): Promise<void> {
    await this.act(user, () => this.store.unlock(user.id), 'admin.users.toast.unlocked');
  }

  protected async create(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.creating()) {
      return;
    }
    this.creating.set(true);
    this.createError.set(null);
    const value = this.form.getRawValue();
    const result = await runAction(
      () => this.store.create({ ...value, phoneNumber: value.phoneNumber.trim() || null }),
      this.messages,
      this.form,
    );
    this.creating.set(false);
    if (result.ok) {
      this.toast.success(this.transloco.translate('admin.users.toast.created'));
      this.form.reset();
      this.reload();
    } else {
      this.createError.set(result.message);
    }
  }

  private async act(
    user: UserAccount,
    action: () => Promise<void>,
    success: string,
  ): Promise<void> {
    this.busyId.set(user.id);
    this.actionError.set(null);
    const result = await runAction(action, this.messages);
    this.busyId.set(null);
    if (result.ok) {
      this.toast.success(this.transloco.translate(success, { name: user.fullName }));
    } else {
      this.actionError.set(result.message);
    }
    // After a conflict the list may be stale, so it is read again either way.
    this.reload();
  }

  private reload(): void {
    this.users.reload();
    this.counts.reload();
  }
}
