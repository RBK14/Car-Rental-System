import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Alert } from '@shared/ui/alert/alert';
import { SummaryRow } from '@shared/ui/booking-summary/booking-summary';
import { Button } from '@shared/ui/button/button';
import { CellDef, DataTable, type DataTableColumn } from '@shared/ui/data-table/data-table';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { IconButton } from '@shared/ui/icon-button/icon-button';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { ErrorState } from '@shared/ui/states/states';
import { ToastService } from '@shared/ui/toast/toast';
import {
  rentalPeriodErrorKey,
  rentalPeriodValidator,
  toRentalPeriod,
} from '@shared/util/dates/rental-period';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { injectListQuery, type ListQueryConfig } from '@shared/util/list/list-query';
import { map, startWith } from 'rxjs';
import { CategoriesStore } from '../data-access/categories-store';
import type { Category } from '../models/admin';

const LIST: ListQueryConfig<object> = {
  filters: {},
  sorts: ['name', 'dailyRate'],
  defaultSort: { field: 'name', direction: 'asc' },
};

/** A positive amount with at most two decimal places (PLN). */
const RATE_PATTERN = /^\d+([.,]\d{1,2})?$/;

function toAmount(text: string): number {
  return Number(text.replace(',', '.'));
}

/**
 * Categories and daily rates (Figma "Administrator 01"). The rate changes separately from the name and applies only to
 * new reservations (RB-07); a category with cars cannot be deleted (`Catalog.CategoryInUse`). The calculator shows
 * the price the backend computes for a period (RB-06).
 */
@Component({
  selector: 'app-categories-page',
  imports: [
    Alert,
    Button,
    CellDef,
    CurrencyPipe,
    DataTable,
    ErrorState,
    FieldControl,
    FormField,
    IconButton,
    PageHeader,
    Pagination,
    ReactiveFormsModule,
    SummaryRow,
    TranslocoPipe,
  ],
  providers: [CategoriesStore],
  templateUrl: './categories-page.html',
  styleUrl: './admin-page.scss',
})
export class CategoriesPage {
  private readonly store = inject(CategoriesStore);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmDialog);
  private readonly fb = inject(NonNullableFormBuilder);

  private readonly list = injectListQuery(LIST);
  protected readonly query = this.list.query;
  protected readonly categories = this.store.list(this.query);
  protected readonly setSort = this.list.setSort;
  protected readonly setPage = this.list.setPage;

  protected readonly columns = computed<readonly DataTableColumn[]>(() => {
    const t = (key: string) => this.transloco.translate(`admin.categories.table.${key}`);
    return [
      { key: 'name', label: t('name'), sortable: true },
      { key: 'dailyRate', label: t('dailyRate'), sortable: true, align: 'end' },
      { key: 'carCount', label: t('carCount'), align: 'end' },
      { key: 'actions', label: t('actions'), hideLabel: true, align: 'end' },
    ];
  });

  /** Category in the edit card; null is a new category. */
  protected readonly selected = signal<Category | null>(null);
  protected readonly saving = signal<'name' | 'rate' | 'create' | null>(null);
  protected readonly editError = signal<string | null>(null);
  protected readonly listError = signal<string | null>(null);

  protected readonly form = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    dailyRate: ['', [Validators.required, Validators.pattern(RATE_PATTERN)]],
  });

  protected readonly calculator = this.fb.group(
    {
      categoryId: ['', Validators.required],
      pickupDate: ['', Validators.required],
      pickupTime: ['10:00', Validators.required],
      returnDate: ['', Validators.required],
      returnTime: ['10:00', Validators.required],
    },
    { validators: rentalPeriodValidator() },
  );
  private readonly calculatorValue = toSignal(
    this.calculator.valueChanges.pipe(
      startWith(null),
      map(() => (this.calculator.valid ? this.calculator.getRawValue() : null)),
    ),
  );
  protected readonly calculatorError = toSignal(
    this.calculator.statusChanges.pipe(map(() => rentalPeriodErrorKey(this.calculator.errors))),
  );
  protected readonly quote = this.store.price(
    computed(() => {
      const value = this.calculatorValue();
      const period = value && toRentalPeriod(value);
      return value && period ? { categoryId: Number(value.categoryId), period } : null;
    }),
  );

  constructor() {
    effect(() => {
      const category = this.selected();
      this.editError.set(null);
      this.form.reset({
        name: category?.name ?? '',
        dailyRate: category ? String(category.dailyRate) : '',
      });
    });
  }

  protected select(category: Category | null): void {
    this.selected.set(category);
  }

  protected async saveName(): Promise<void> {
    const category = this.selected();
    const control = this.form.controls.name;
    control.markAsTouched();
    if (!category || control.invalid) {
      return;
    }
    await this.save('name', () => this.store.rename(category.id, control.value.trim()), 'renamed');
  }

  protected async saveRate(): Promise<void> {
    const category = this.selected();
    const control = this.form.controls.dailyRate;
    control.markAsTouched();
    if (!category || control.invalid) {
      return;
    }
    await this.save(
      'rate',
      () => this.store.changeRate(category.id, toAmount(control.value)),
      'rateChanged',
    );
  }

  protected async create(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }
    const { name, dailyRate } = this.form.getRawValue();
    await this.save('create', () => this.store.create(name.trim(), toAmount(dailyRate)), 'created');
  }

  protected async delete(category: Category): Promise<void> {
    const confirmed = await this.confirm.open({
      title: this.transloco.translate('admin.categories.deleteDialog.title', {
        name: category.name,
      }),
      message: this.transloco.translate('admin.categories.deleteDialog.message'),
      confirmLabel: this.transloco.translate('admin.categories.deleteDialog.confirm'),
      tone: 'danger',
    });
    if (!confirmed) {
      return;
    }
    this.listError.set(null);
    const result = await runAction(() => this.store.delete(category.id), this.messages);
    if (result.ok) {
      this.toast.success(this.transloco.translate('admin.categories.toast.deleted'));
      if (this.selected()?.id === category.id) {
        this.selected.set(null);
      }
    } else {
      this.listError.set(result.message);
    }
    this.categories.reload();
  }

  private async save(
    kind: 'name' | 'rate' | 'create',
    action: () => Promise<unknown>,
    success: string,
  ): Promise<void> {
    this.saving.set(kind);
    this.editError.set(null);
    const result = await runAction(action, this.messages, this.form);
    this.saving.set(null);
    if (result.ok) {
      this.toast.success(this.transloco.translate(`admin.categories.toast.${success}`));
      if (kind === 'create') {
        this.form.reset();
      }
      this.categories.reload();
    } else {
      this.editError.set(result.message);
      if (result.error?.status === 409) {
        this.categories.reload();
      }
    }
  }
}
