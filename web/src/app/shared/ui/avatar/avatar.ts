import { Component, computed, input } from '@angular/core';

export type AvatarSize = 'sm' | 'md' | 'lg';

/** Avatar with initials ("Avatar" in Figma). Decorative: the name is always shown next to it. */
@Component({
  selector: 'app-avatar',
  template: `{{ initials() }}`,
  host: { '[class]': '"avatar avatar--" + size()', 'aria-hidden': 'true' },
  styles: `
    :host {
      display: inline-flex;
      flex-shrink: 0;
      align-items: center;
      justify-content: center;
      border-radius: var(--radius-full);
      background: var(--color-bg-brand-soft);
      color: var(--color-text-brand);
      font: var(--font-label-md);
      text-transform: uppercase;
    }

    :host(.avatar--sm) {
      width: 32px;
      height: 32px;
    }

    :host(.avatar--md) {
      width: 40px;
      height: 40px;
    }

    :host(.avatar--lg) {
      width: 56px;
      height: 56px;
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
    }
  `,
})
export class Avatar {
  /** Full name; the avatar shows the first letters of its first two words. */
  readonly name = input.required<string>();
  readonly size = input<AvatarSize>('sm');

  protected readonly initials = computed(() =>
    this.name()
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0))
      .join(''),
  );
}
