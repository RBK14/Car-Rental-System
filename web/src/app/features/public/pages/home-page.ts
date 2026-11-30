import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '@shared/ui/button/button';
import { FeatureItem } from '@shared/ui/content/content';
import { Icon } from '@shared/ui/icon/icon';
import { SectionHeader } from '@shared/ui/page-header/page-header';
import { AppPaths } from '@core/config/app-paths';
import { toQueryParams } from '../data-access/search-criteria';
import type { RentalMoments } from '../models/catalog';
import { FeaturedCars } from './featured-cars';
import { PeriodSearch } from '../ui/period-search';

/** Home page (Figma "01 Strona główna"): the search bar, popular cars and how it works. */
@Component({
  selector: 'app-home-page',
  imports: [
    Button,
    FeatureItem,
    FeaturedCars,
    Icon,
    PeriodSearch,
    RouterLink,
    SectionHeader,
    TranslocoPipe,
  ],
  template: `
    <section class="hero">
      <img class="hero__glow" src="images/auth-glow.svg" alt="" width="1000" height="900" />
      <div class="container hero__inner">
        <p class="hero__eyebrow">{{ 'public.home.eyebrow' | transloco }}</p>
        <h1 class="hero__title">{{ 'public.home.headline' | transloco }}</h1>
        <p class="hero__lead">{{ 'public.home.lead' | transloco }}</p>
        <app-period-search class="hero__search" (searched)="search($event)" />
      </div>
    </section>

    @defer (on viewport) {
      <section class="container section">
        <app-section-header
          [title]="'public.home.popular.title' | transloco"
          [subtitle]="'public.home.popular.subtitle' | transloco"
        >
          <a app-button variant="ghost" [routerLink]="routes.cars">
            {{ 'public.home.popular.all' | transloco }}
            <app-icon name="arrow-right" [size]="18" />
          </a>
        </app-section-header>
        <app-featured-cars />
      </section>
    } @placeholder {
      <div class="section-placeholder"></div>
    }

    <section id="jak-to-dziala" class="container section" tabindex="-1">
      <app-section-header
        [title]="'public.home.howItWorks.title' | transloco"
        [subtitle]="'public.home.howItWorks.subtitle' | transloco"
      />
      <div class="steps">
        @for (step of steps; track step.key; let index = $index) {
          <app-feature-item
            [icon]="step.icon"
            [step]="'0' + (index + 1)"
            [title]="'public.home.howItWorks.steps.' + step.key + '.title' | transloco"
          >
            {{ 'public.home.howItWorks.steps.' + step.key + '.body' | transloco }}
          </app-feature-item>
        }
      </div>
    </section>
  `,
  styles: `
    :host {
      display: block;
    }

    .hero {
      position: relative;
      padding-block: var(--space-64);
      overflow: hidden;
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
    }

    /* The green glow of the sign-in brand panel (auth layout), behind the headline. */
    .hero__glow {
      position: absolute;
      top: -120px;
      left: -160px;
      width: 1000px;
      max-width: none;
      height: 900px;
      pointer-events: none;
    }

    .hero__inner {
      position: relative;
      display: flex;
      flex-direction: column;
      gap: var(--space-16);
    }

    .hero__eyebrow {
      font: var(--font-overline);
      letter-spacing: var(--tracking-overline);
      text-transform: uppercase;
      color: var(--color-text-inverse-muted);
    }

    .hero__title {
      max-width: 14ch;
      font: var(--font-display-xl);
      letter-spacing: var(--tracking-display-xl);
    }

    .hero__lead {
      max-width: 60ch;
      font: var(--font-body-lg);
      color: var(--color-text-inverse-muted);
    }

    .hero__search {
      margin-top: var(--space-24);
      color: var(--color-text-primary);
    }

    .section {
      display: flex;
      flex-direction: column;
      gap: var(--space-24);
      padding-block: var(--space-64) 0;
    }

    .section:last-child {
      padding-bottom: var(--space-64);
    }

    .section:focus {
      outline: none;
    }

    .section-placeholder {
      min-height: 480px;
    }

    .steps {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: var(--space-24);
    }
  `,
})
export class HomePage {
  private readonly router = inject(Router);
  protected readonly routes = AppPaths;

  protected readonly steps = [
    { key: 'search', icon: 'calendar' },
    { key: 'book', icon: 'credit-card' },
    { key: 'drive', icon: 'key' },
  ] as const;

  protected search(period: RentalMoments): void {
    void this.router.navigate([AppPaths.book], {
      queryParams: toQueryParams({ pickup: period.pickup, return: period.return }),
    });
  }
}
