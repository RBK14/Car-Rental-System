import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

export type IconButtonVariant = 'outline' | 'ghost' | 'inverse';

/**
 * Button with only an icon ("Icon Button" in Figma): table actions, closing dialogs. Its content is the accessible
 * name, read by screen readers and hidden on screen: `<button app-icon-button icon="x">Zamknij</button>`.
 */
@Component({
  selector: 'button[app-icon-button], a[app-icon-button]',
  imports: [Icon],
  template: `<app-icon [name]="icon()" [size]="18" /><span class="visually-hidden"
      ><ng-content
    /></span>`,
  host: {
    '[class]': '"icon-button icon-button--" + variant()',
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 36px;
      height: 36px;
      padding: 0;
      border: 1px solid transparent;
      border-radius: var(--radius-md);
      background: transparent;
      color: var(--color-icon-default);
      cursor: pointer;
      transition: background-color var(--duration-fast) var(--easing-standard);
    }

    :host(.icon-button--outline) {
      background: var(--color-bg-surface);
      border-color: var(--color-border-default);
      box-shadow: var(--shadow-xs);
    }

    :host(.icon-button--outline:hover),
    :host(.icon-button--ghost:hover) {
      background: var(--color-bg-hover);
      color: var(--color-icon-strong);
    }

    :host(.icon-button--inverse) {
      color: var(--color-icon-inverse-muted);
    }

    :host(.icon-button--inverse:hover) {
      background: var(--color-bg-inverse-subtle-hover);
      color: var(--color-icon-inverse);
    }

    :host([disabled]) {
      opacity: 0.5;
      cursor: not-allowed;
    }
  `,
})
export class IconButton {
  readonly icon = input.required<IconName>();
  readonly variant = input<IconButtonVariant>('outline');
}
