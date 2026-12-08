import { NgOptimizedImage } from '@angular/common';
import { booleanAttribute, Component, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Icon } from '../icon/icon';

/**
 * Photo of a car ("Car Photo" in Figma). The photo is optional in the API, so without `src` it shows a placeholder.
 * Fills its container; the parent sets the size and the corner radius.
 */
@Component({
  selector: 'app-car-photo',
  imports: [Icon, NgOptimizedImage, TranslocoPipe],
  template: `
    @if (src(); as url) {
      <img [ngSrc]="url" [alt]="alt()" fill [priority]="priority()" />
    } @else {
      <span class="car-photo__placeholder">
        <app-icon name="car" [size]="size() === 'lg' ? 32 : 18" />
        @if (size() === 'lg') {
          <span>{{ 'ui.carPhoto.missing' | transloco }}</span>
        } @else {
          <span class="visually-hidden">{{ 'ui.carPhoto.missing' | transloco }}</span>
        }
      </span>
    }
  `,
  styles: `
    :host {
      position: relative;
      display: block;
      overflow: hidden;
      background: var(--color-bg-photo);
    }

    img {
      object-fit: cover;
    }

    .car-photo__placeholder {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: var(--space-6);
      width: 100%;
      height: 100%;
      background: var(--color-bg-subtle);
      color: var(--color-text-tertiary);
      font: var(--font-caption-md);
    }
  `,
})
export class CarPhoto {
  readonly src = input<string | null>(null);
  /** Description of the photo, e.g. "Toyota Corolla". */
  readonly alt = input.required<string>();
  readonly size = input<'lg' | 'sm'>('lg');
  readonly priority = input(false, { transform: booleanAttribute });
}
