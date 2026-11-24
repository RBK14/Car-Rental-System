import { Component } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { PageHeader } from '@shared/ui/page-header/page-header';

/** Terms of the rental (Figma "14 Regulamin"): static text with the rules RB-06, RB-08, RB-21, RB-23 and RB-28. */
@Component({
  selector: 'app-terms-page',
  imports: [PageHeader, TranslocoPipe],
  template: `
    <div class="container page">
      <app-page-header
        [title]="'public.terms.heading' | transloco"
        [subtitle]="'public.terms.subtitle' | transloco"
      />
      <ol class="sections">
        @for (section of sections; track section; let index = $index) {
          <li class="section">
            <h2 class="section__title">
              §{{ index + 1 }}. {{ 'public.terms.sections.' + section + '.title' | transloco }}
            </h2>
            <p class="section__body">
              {{ 'public.terms.sections.' + section + '.body' | transloco }}
            </p>
          </li>
        }
      </ol>
    </div>
  `,
  styles: `
    .page {
      display: flex;
      flex-direction: column;
      gap: var(--space-32);
      max-width: 860px;
      padding-block: var(--space-32) var(--space-64);
    }

    .sections {
      display: flex;
      flex-direction: column;
      gap: var(--space-24);
      list-style: none;
    }

    .section {
      display: flex;
      flex-direction: column;
      gap: var(--space-8);
      padding: var(--space-24);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
    }

    .section__title {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
    }

    .section__body {
      font: var(--font-body-md);
      color: var(--color-text-secondary);
    }
  `,
})
export class TermsPage {
  // Order of the booking: RB-28, RB-06 and RB-07, RB-08 and RB-21, RB-23, RB-31.
  protected readonly sections = ['booking', 'price', 'payment', 'cancellation', 'return'] as const;
}
