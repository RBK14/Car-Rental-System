import { booleanAttribute, Component, computed, ElementRef, inject, input } from '@angular/core';
import { Spinner } from '../spinner/spinner';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost' | 'dark' | 'danger' | 'inverse';
export type ButtonSize = 'sm' | 'md' | 'lg';

/**
 * Button of the design system ("Button" in Figma) on a native `<button>` or `<a>`. Icons go inside as `<app-icon>`
 * with the size of the button (SM 16, MD 18, LG 20).
 * `loading` blocks the button, shows a spinner and sets `aria-busy`.
 */
@Component({
  selector: 'button[app-button], a[app-button]',
  imports: [Spinner],
  template: `
    @if (loading()) {
      <app-spinner class="button__spinner" [size]="iconSize()" />
    }
    <ng-content />
  `,
  host: {
    class: 'button',
    '[class]': 'classes()',
    '[attr.aria-busy]': 'loading() || null',
    '[attr.disabled]': 'isNativeButton && (disabled() || loading()) ? "" : null',
    '[attr.aria-disabled]': '!isNativeButton && (disabled() || loading()) ? "true" : null',
  },
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: var(--space-8);
      border: 1px solid transparent;
      border-radius: var(--radius-md);
      text-decoration: none;
      white-space: nowrap;
      cursor: pointer;
      transition:
        background-color var(--duration-fast) var(--easing-standard),
        border-color var(--duration-fast) var(--easing-standard);
    }

    :host(.button--sm) {
      height: 36px;
      padding: var(--space-8) var(--space-12);
      font: var(--font-body-sm-semibold);
    }

    :host(.button--md) {
      height: 44px;
      padding: var(--space-12) var(--space-18);
      font: var(--font-body-md-semibold);
    }

    :host(.button--lg) {
      height: 52px;
      padding: var(--space-16) var(--space-24);
      font: var(--font-body-md-semibold);
    }

    :host(.button--block) {
      width: 100%;
    }

    :host(.button--primary) {
      background: var(--color-bg-brand);
      color: var(--color-text-inverse);
    }

    :host(.button--primary:hover) {
      background: var(--color-bg-brand-hover);
    }

    :host(.button--secondary) {
      background: var(--color-bg-surface);
      border-color: var(--color-border-strong);
      color: var(--color-text-primary);
      box-shadow: var(--shadow-xs);
    }

    :host(.button--secondary:hover) {
      background: var(--color-bg-hover);
    }

    :host(.button--ghost) {
      background: transparent;
      color: var(--color-text-brand);
    }

    :host(.button--ghost:hover) {
      background: var(--color-bg-brand-subtle);
    }

    :host(.button--dark) {
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
    }

    :host(.button--dark:hover) {
      background: var(--color-bg-inverse-hover);
    }

    :host(.button--danger) {
      background: var(--color-bg-danger-subtle);
      color: var(--color-text-danger);
    }

    :host(.button--danger:hover) {
      background: var(--color-bg-danger-hover);
    }

    :host(.button--inverse) {
      background: transparent;
      border-color: var(--color-border-inverse);
      color: var(--color-text-inverse);
    }

    :host(.button--inverse:hover) {
      background: var(--color-bg-inverse-subtle-hover);
    }

    :host([disabled]),
    :host([aria-disabled='true']) {
      opacity: 0.55;
      cursor: not-allowed;
      pointer-events: none;
    }

    :host([aria-busy='true']) {
      opacity: 0.8;
    }
  `,
})
export class Button {
  readonly variant = input<ButtonVariant>('primary');
  readonly size = input<ButtonSize>('md');
  readonly loading = input(false, { transform: booleanAttribute });
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly block = input(false, { transform: booleanAttribute });

  protected readonly isNativeButton =
    inject<ElementRef<HTMLElement>>(ElementRef).nativeElement.tagName === 'BUTTON';

  protected readonly iconSize = computed(() => ({ sm: 16, md: 18, lg: 20 })[this.size()]);

  protected readonly classes = computed(
    () =>
      `button button--${this.variant()} button--${this.size()}${this.block() ? ' button--block' : ''}`,
  );
}
