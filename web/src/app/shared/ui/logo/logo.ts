import { Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';

/** Logotype "AUTO." ("Logo" in Figma): `dark` on dark backgrounds, `light` on light ones. */
@Component({
  selector: 'app-logo',
  imports: [TranslocoPipe],
  template: `<span aria-hidden="true"
      >{{ 'ui.logo.text' | transloco }}<span class="logo__dot">.</span></span
    >
    <span class="visually-hidden">{{ 'app.name' | transloco }}</span>`,
  host: { '[class]': '"logo logo--" + theme()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      font: var(--font-logo);
      letter-spacing: var(--tracking-logo);
      white-space: nowrap;
    }

    :host(.logo--dark) {
      color: var(--color-text-inverse);
    }

    :host(.logo--light) {
      color: var(--color-text-primary);
    }

    .logo__dot {
      color: var(--color-icon-brand);
    }
  `,
})
export class Logo {
  readonly theme = input<'dark' | 'light'>('dark');
}
