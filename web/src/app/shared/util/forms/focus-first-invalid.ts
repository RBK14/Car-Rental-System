import { afterNextRender, Injector } from '@angular/core';

/**
 * After the next render, moves the focus to the first control inside `root` marked `aria-invalid="true"`.
 *
 * Call it when a submit is rejected by validation: keyboard and screen reader users then land on the problem instead
 * of staying on the submit button, and the screen reader reads the error linked by `aria-describedby` (WCAG 3.3.1).
 */
export function focusFirstInvalid(root: HTMLElement, injector: Injector): void {
  afterNextRender(() => root.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(), {
    injector,
  });
}
