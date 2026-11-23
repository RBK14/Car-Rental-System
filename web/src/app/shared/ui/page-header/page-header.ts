import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';

export interface Breadcrumb {
  readonly label: string;
  /** Link of the crumb; the last crumb (the current page) has none. */
  readonly link?: string;
}

/** Heading of a screen ("Page Header" in Figma): breadcrumb, title, subtitle and actions (projected). */
@Component({
  selector: 'app-page-header',
  imports: [RouterLink, TranslocoPipe],
  template: `
    <div class="page-header__text">
      @if (breadcrumbs().length > 0) {
        <nav [attr.aria-label]="'ui.pageHeader.breadcrumb' | transloco">
          <ol class="page-header__crumbs" role="list">
            @for (crumb of breadcrumbs(); track $index; let last = $last) {
              <li class="page-header__crumb">
                @if (crumb.link && !last) {
                  <a [routerLink]="crumb.link">{{ crumb.label }}</a>
                } @else {
                  <span [attr.aria-current]="last ? 'page' : null">{{ crumb.label }}</span>
                }
              </li>
            }
          </ol>
        </nav>
      }
      <h1 class="page-header__title">{{ title() }}</h1>
      @if (subtitle(); as text) {
        <p class="page-header__subtitle">{{ text }}</p>
      }
    </div>
    <div class="page-header__actions"><ng-content /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-end;
      justify-content: space-between;
      gap: var(--space-16);
    }

    .page-header__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-6);
    }

    .page-header__crumbs {
      display: flex;
      flex-wrap: wrap;
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .page-header__crumb + .page-header__crumb::before {
      content: '/';
      padding-inline: var(--space-8);
    }

    .page-header__crumb a {
      color: inherit;
      text-decoration: none;
    }

    .page-header__crumb a:hover {
      color: var(--color-text-primary);
      text-decoration: underline;
    }

    .page-header__title {
      font: var(--font-h2);
      letter-spacing: var(--tracking-h2);
      color: var(--color-text-primary);
    }

    .page-header__subtitle {
      font: var(--font-body-md);
      color: var(--color-text-secondary);
    }

    .page-header__actions {
      display: flex;
      align-items: center;
      gap: var(--space-12);
    }
  `,
})
export class PageHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);
  readonly breadcrumbs = input<readonly Breadcrumb[]>([]);
}

/** Heading of a card or section ("Section Header" in Figma) with an optional action (projected). */
@Component({
  selector: 'app-section-header',
  template: `
    <div class="section-header__text">
      <h2 class="section-header__title">{{ title() }}</h2>
      @if (subtitle(); as text) {
        <p class="section-header__subtitle">{{ text }}</p>
      }
    </div>
    <ng-content />
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-16);
    }

    .section-header__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }

    .section-header__title {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
      color: var(--color-text-primary);
    }

    .section-header__subtitle {
      font: var(--font-body-sm);
      color: var(--color-text-tertiary);
    }
  `,
})
export class SectionHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);
}
