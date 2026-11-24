import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';

/** List item with a check mark: equipment, benefits ("Check Item" in Figma). */
@Component({
  selector: 'app-check-item',
  imports: [Icon],
  template: `
    <span class="check-item__mark"><app-icon name="check" [size]="13" /></span>
    <span class="check-item__label"><ng-content /></span>
  `,
  host: { '[class]': '"check-item check-item--" + theme()' },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-10);
      font: var(--font-body-sm-medium);
    }

    .check-item__mark {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 22px;
      height: 22px;
      border-radius: var(--radius-full);
      color: var(--color-icon-brand);
      flex-shrink: 0;
    }

    :host(.check-item--light) {
      color: var(--color-text-primary);
    }

    :host(.check-item--light) .check-item__mark {
      background: var(--color-bg-brand-soft);
    }

    :host(.check-item--dark) {
      color: var(--color-text-inverse-muted);
    }

    :host(.check-item--dark) .check-item__mark {
      background: var(--color-bg-inverse-elevated);
    }
  `,
})
export class CheckItem {
  readonly theme = input<'light' | 'dark'>('light');
}
