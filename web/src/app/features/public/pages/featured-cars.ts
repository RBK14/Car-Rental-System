import { Component, inject } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CarCard } from '@shared/ui/car-card/car-card';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { CatalogStore } from '../data-access/catalog-store';
import { CarSpecsPipe } from '../ui/car-specs';

/** "Popularne samochody" of the home page, priced per day (no period yet). */
@Component({
  selector: 'app-featured-cars',
  imports: [CarCard, CarSpecsPipe, EmptyState, ErrorState, Skeleton, TranslocoPipe],
  template: `
    @if (cars.error()) {
      <app-error-state (retry)="cars.reload()" />
    } @else if (cars.value(); as items) {
      @if (items.length) {
        <ul class="cars" role="list">
          @for (car of items; track car.id) {
            <li>
              <app-car-card
                [name]="car.name"
                [category]="car.category"
                [specs]="car | carSpecs"
                [price]="car.dailyRate"
                [photoUrl]="car.photoUrl"
                [link]="['/samochody', car.id]"
              />
            </li>
          }
        </ul>
      } @else {
        <app-empty-state icon="car" [title]="'public.home.popular.empty' | transloco" />
      }
    } @else {
      <div
        class="cars"
        role="status"
        [attr.aria-label]="'common.loading' | transloco"
        aria-busy="true"
      >
        @for (item of [1, 2, 3]; track item) {
          <app-skeleton height="380px" />
        }
      </div>
    }
  `,
  styles: `
    .cars {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
      gap: var(--space-24);
    }

    .cars > li {
      display: grid;
    }
  `,
})
export class FeaturedCars {
  protected readonly cars = inject(CatalogStore).featured();
}
