import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Pagination } from '@shared/ui/pagination/pagination';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { map } from 'rxjs';
import { CatalogStore } from '../data-access/catalog-store';
import { SearchParams } from '../data-access/search-criteria';
import { FleetCarTile } from '../ui/fleet-car-tile';

/** Cars per page: four rows of the grid. */
const FLEET_PAGE_SIZE = 12;

function pageOf(value: unknown): number {
  const page = typeof value === 'string' && /^\d+$/.test(value) ? Number(value) : NaN;
  return Number.isSafeInteger(page) && page > 0 ? page : 1;
}

/**
 * The cars the rental has, without a period ("Samochody"): a tile per car with its daily rate and a panel with the
 * details on hover or focus. Checking which cars are free in a period is the job of "Zarezerwuj". The page is in the
 * URL (web/AGENTS.md).
 */
@Component({
  selector: 'app-fleet-page',
  imports: [EmptyState, ErrorState, FleetCarTile, PageHeader, Pagination, Skeleton, TranslocoPipe],
  template: `
    <div class="container page">
      <app-page-header
        [title]="'public.fleet.heading' | transloco"
        [subtitle]="'public.fleet.subtitle' | transloco"
      />

      <section [attr.aria-busy]="cars.isLoading() || null">
        @if (cars.error()) {
          <app-error-state (retry)="cars.reload()" />
        } @else if (cars.value(); as result) {
          @if (result.items.length) {
            <ul class="grid" role="list" [attr.aria-label]="'public.fleet.heading' | transloco">
              @for (car of result.items; track car.id) {
                <li><app-fleet-car-tile [car]="car" /></li>
              }
            </ul>
            <app-pagination
              [page]="result.page"
              [pageSize]="result.pageSize"
              [totalCount]="result.totalCount"
              (pageChange)="changePage($event)"
            />
          } @else {
            <app-empty-state icon="car" [title]="'public.fleet.empty' | transloco" />
          }
        } @else {
          <div
            class="grid"
            role="status"
            [attr.aria-label]="'common.loading' | transloco"
            aria-busy="true"
          >
            @for (item of [1, 2, 3, 4, 5, 6]; track item) {
              <app-skeleton height="400px" />
            }
          </div>
        }
      </section>
    </div>
  `,
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--space-24);
      padding-block: var(--space-32) var(--space-64);
    }

    section {
      display: flex;
      flex-direction: column;
      gap: var(--space-32);
    }

    /* Room for the details panel of the last row. */
    .grid:has(app-fleet-car-tile) {
      padding-bottom: var(--space-64);
    }

    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: var(--space-24);
    }

    .grid > li {
      display: grid;
    }
  `,
})
export class FleetPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  private readonly page = toSignal(
    this.route.queryParams.pipe(map((params) => pageOf(params[SearchParams.page]))),
    { initialValue: pageOf(this.route.snapshot.queryParams[SearchParams.page]) },
  );

  protected readonly cars = inject(CatalogStore).fleet(this.page, FLEET_PAGE_SIZE);

  protected changePage(page: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [SearchParams.page]: page === 1 ? null : page },
    });
  }
}
