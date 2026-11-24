import { Component, computed, input } from '@angular/core';
import type { IconName } from './icon-name';

/**
 * Icon from the sprite `public/icons.svg` ("Ikony" in Figma). Decorative by default (`aria-hidden`); with `label` it
 * is an image with that accessible name. Colour comes from `currentColor`.
 */
@Component({
  selector: 'app-icon',
  template: `
    <svg
      [attr.width]="size()"
      [attr.height]="size()"
      [attr.role]="label() ? 'img' : null"
      [attr.aria-label]="label()"
      [attr.aria-hidden]="label() ? null : 'true'"
      focusable="false"
    >
      <use [attr.href]="href()" />
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
      flex-shrink: 0;
      line-height: 0;
    }
  `,
})
export class Icon {
  readonly name = input.required<IconName>();
  readonly size = input(20);
  readonly label = input<string | null>(null);

  protected readonly href = computed(() => `icons.svg#${this.name()}`);
}
