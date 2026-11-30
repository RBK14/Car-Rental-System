import { computed, inject, Injectable, type Signal } from '@angular/core';
import { getPricePreviewResource } from '@api/generated/catalog/catalog.resource';
import { CategoriesService } from '@api/generated/categories/categories.service';
import { listCategoriesResource } from '@api/generated/categories/categories.resource';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { toPageParams, type ListQuery } from '@shared/util/list/list-query';
import type { PageResult } from '@shared/util/paging/page';
import type { RentalPeriod } from '@shared/util/dates/rental-period';
import { firstValueFrom } from 'rxjs';
import type { Category, PriceQuote } from '../models/admin';

/** Categories and daily rates (`/api/admin/categories`, CRS-97); the price preview from `/api/catalog/price` (CRS-108). */
@Injectable()
export class CategoriesStore {
  private readonly categories = inject(CategoriesService);

  list(query: Signal<ListQuery<object>>): DataResource<PageResult<Category>> {
    const params = computed(() => toPageParams(query()));
    return mapResource(listCategoriesResource(params), (page) => page);
  }

  /** Price of a period in a category, computed by the backend (RB-06); no request without both. */
  price(
    request: Signal<{ categoryId: number; period: RentalPeriod } | null>,
  ): DataResource<PriceQuote> {
    const params = computed(() => {
      const value = request();
      return value ? { categoryId: value.categoryId, ...value.period } : undefined;
    });
    return mapResource(getPricePreviewResource(params), (quote) => quote);
  }

  async create(name: string, dailyRate: number): Promise<Category> {
    return firstValueFrom(this.categories.createCategory({ name, dailyRate }));
  }

  async rename(id: number, name: string): Promise<void> {
    await firstValueFrom(this.categories.renameCategory(id, { name }));
  }

  /** New rate; reservations keep the rate they were made with (RB-07). */
  async changeRate(id: number, dailyRate: number): Promise<void> {
    await firstValueFrom(this.categories.changeCategoryDailyRate(id, { dailyRate }));
  }

  async delete(id: number): Promise<void> {
    await firstValueFrom(this.categories.deleteCategory(id));
  }
}
