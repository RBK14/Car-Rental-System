import { Component, input } from '@angular/core';

/**
 * Loading indicator. Decorative by default (the busy element carries `aria-busy`); with `label` it announces itself as
 * a status.
 */
@Component({
  selector: 'app-spinner',
  template: `<span class="spinner" [style.width.px]="size()" [style.height.px]="size()"></span>
    @if (label(); as text) {
      <span class="visually-hidden">{{ text }}</span>
    }`,
  host: {
    '[attr.role]': 'label() ? "status" : null',
    '[attr.aria-hidden]': 'label() ? null : "true"',
  },
  styles: `
    :host {
      display: inline-flex;
      color: inherit;
    }

    .spinner {
      display: block;
      border: 2px solid currentColor;
      border-right-color: transparent;
      border-radius: var(--radius-full);
      animation: spin 0.7s linear infinite;
    }

    @keyframes spin {
      to {
        transform: rotate(360deg);
      }
    }
  `,
})
export class Spinner {
  readonly size = input(20);
  readonly label = input<string | null>(null);
}
