import { booleanAttribute, Component, input } from '@angular/core';

/**
 * Link variant of the tabs for views switched by the URL (e.g. `?status=...`): a `<nav>` with links, the current one
 * marked with `aria-current="page"`. Looks like `app-tabs`.
 */
@Component({
  selector: 'app-tab-nav',
  template: `<nav class="tab-nav" [attr.aria-label]="label()"><ng-content /></nav>`,
  styles: `
    .tab-nav {
      display: inline-flex;
      gap: var(--space-4);
      padding: var(--space-4);
      border-radius: var(--radius-md);
      background: var(--color-bg-subtle);
    }
  `,
})
export class TabNav {
  readonly label = input.required<string>();
}

/** Link inside `app-tab-nav`. */
@Component({
  selector: 'a[app-tab-link]',
  template: `<ng-content />`,
  host: { '[attr.aria-current]': 'active() ? "page" : null' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-8);
      padding: var(--space-8) var(--space-16);
      border-radius: var(--radius-sm);
      font: var(--font-body-sm-semibold);
      color: var(--color-text-tertiary);
      text-decoration: none;
      white-space: nowrap;
    }

    :host(:hover) {
      color: var(--color-text-primary);
    }

    :host([aria-current='page']) {
      background: var(--color-bg-surface);
      color: var(--color-text-primary);
      box-shadow: var(--shadow-sm);
    }
  `,
})
export class TabLink {
  readonly active = input(false, { transform: booleanAttribute });
}
