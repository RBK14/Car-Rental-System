import { Component, input } from '@angular/core';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

let nextId = 0;

/**
 * Field of the search bar ("Search Field" in Figma): icon, caption and a projected native control (`input` of type
 * `date` or `time`, or a static text). The caption labels the control through `controlId`.
 */
@Component({
  selector: 'app-search-field',
  imports: [Icon],
  template: `
    <app-icon [name]="icon()" [size]="22" />
    <span class="search-field__text">
      @if (label(); as text) {
        <label class="search-field__label" [for]="controlId">{{ text }}</label>
      }
      <span class="search-field__control"><ng-content /></span>
    </span>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      min-width: 0;
      padding: var(--space-8) var(--space-16);
      border-radius: var(--radius-md);
      color: var(--color-icon-default);
    }

    :host(:focus-within) {
      background: var(--color-bg-canvas);
    }

    .search-field__text {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
      min-width: 0;
    }

    .search-field__label {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .search-field__control {
      font: var(--font-body-lg-semibold);
      color: var(--color-text-primary);
    }
  `,
})
export class SearchField {
  readonly icon = input.required<IconName>();
  readonly label = input<string | null>(null);
  /** Id to put on the projected control, so the caption labels it. */
  readonly controlId = `search-field-${++nextId}`;
}

/**
 * Rental period search ("Search Bar" in Figma): a white bar with `app-search-field`s, separators
 * (`app-search-bar-separator`) and the submit button, all projected. The validation of the period (RB-02) belongs to
 * the page's form.
 */
@Component({
  selector: 'app-search-bar',
  template: `<ng-content />`,
  host: { role: 'search' },
  styles: `
    :host {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: var(--space-8);
      padding: var(--space-16);
      border-radius: var(--radius-xl);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-lg);
    }
  `,
})
export class SearchBar {}

@Component({
  selector: 'app-search-bar-separator',
  template: '',
  host: { 'aria-hidden': 'true' },
  styles: `
    :host {
      width: 1px;
      height: 40px;
      background: var(--color-border-default);
    }
  `,
})
export class SearchBarSeparator {}
