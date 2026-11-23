import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

/** Vehicle parameter: icon, label and an optional sublabel ("Spec Item" in Figma). */
@Component({
  selector: 'app-spec-item',
  imports: [Icon],
  template: `
    <app-icon [name]="icon()" [size]="18" />
    <span class="spec-item__text">
      <span class="spec-item__label">{{ label() }}</span>
      @if (sublabel(); as sub) {
        <span class="spec-item__sublabel">{{ sub }}</span>
      }
    </span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-8);
      color: var(--color-icon-default);
    }

    .spec-item__text {
      display: flex;
      flex-direction: column;
    }

    .spec-item__label {
      font: var(--font-body-sm-medium);
      color: var(--color-text-secondary);
    }

    .spec-item__sublabel {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }
  `,
})
export class SpecItem {
  readonly icon = input.required<IconName>();
  readonly label = input.required<string>();
  readonly sublabel = input<string | null>(null);
}
