import { Component } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { MAIN_CONTENT_ID } from './main-content';

/** "Przejdź do treści": the first focusable element of every layout, visible on focus (WN-08). */
@Component({
  selector: 'app-skip-link',
  imports: [TranslocoPipe],
  template: `<a class="skip-link" [href]="'#' + target" (click)="skip($event)">{{
    'layout.skipLink' | transloco
  }}</a>`,
  styles: `
    /* Out of the layout's flow and grid, so it takes no cell of the page. */
    :host {
      position: absolute;
      top: 0;
      left: 0;
    }

    .skip-link {
      position: absolute;
      top: var(--space-8);
      left: var(--space-8);
      z-index: var(--z-skip-link);
      padding: var(--space-10) var(--space-16);
      border-radius: var(--radius-md);
      background: var(--color-bg-brand);
      color: var(--color-text-inverse);
      font: var(--font-body-sm-semibold);
      text-decoration: none;
      transform: translateY(-200%);
    }

    .skip-link:focus {
      transform: none;
    }
  `,
})
export class SkipLink {
  protected readonly target = MAIN_CONTENT_ID;

  // The router would treat the fragment link as a navigation; focus the main content directly instead.
  protected skip(event: Event): void {
    event.preventDefault();
    document.getElementById(this.target)?.focus();
  }
}
