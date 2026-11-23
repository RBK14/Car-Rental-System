import {
  Component,
  computed,
  contentChildren,
  ElementRef,
  input,
  model,
  viewChildren,
} from '@angular/core';

let nextId = 0;

/** One tab of `app-tabs`: a value, a label and an optional counter. Rendered by the parent. */
@Component({
  selector: 'app-tab',
  template: '',
})
export class Tab {
  readonly value = input.required<string>();
  readonly label = input.required<string>();
  readonly count = input<number | null>(null);
  readonly disabled = input(false);
}

/**
 * Segmented tabs ("Tab" in Figma) following the ARIA tabs pattern: arrow keys, Home and End move between tabs and
 * select them. The selected value is a model, so a page can keep it in the query params. `panelId` links the tabs
 * with the element showing the selected content.
 */
@Component({
  selector: 'app-tabs',
  template: `
    <div class="tabs" role="tablist" [attr.aria-label]="label()">
      @for (tab of tabs(); track tab.value(); let index = $index) {
        <button
          #tabButton
          type="button"
          role="tab"
          class="tabs__tab"
          [id]="tabId(tab.value())"
          [attr.aria-selected]="tab.value() === value()"
          [attr.aria-controls]="panelId()"
          [attr.tabindex]="tab.value() === focusableValue() ? 0 : -1"
          [disabled]="tab.disabled()"
          (click)="select(tab.value())"
          (keydown)="onKeydown($event, index)"
        >
          {{ tab.label() }}
          @if (tab.count() !== null) {
            <span class="tabs__count">{{ tab.count() }}</span>
          }
        </button>
      }
    </div>
  `,
  styles: `
    .tabs {
      display: inline-flex;
      gap: var(--space-4);
      padding: var(--space-4);
      border-radius: var(--radius-md);
      background: var(--color-bg-subtle);
    }

    .tabs__tab {
      display: inline-flex;
      align-items: center;
      gap: var(--space-8);
      padding: var(--space-8) var(--space-16);
      border: 0;
      border-radius: var(--radius-sm);
      background: transparent;
      font: var(--font-body-sm-semibold);
      color: var(--color-text-tertiary);
      white-space: nowrap;
    }

    .tabs__tab:hover {
      color: var(--color-text-primary);
    }

    .tabs__tab[aria-selected='true'] {
      background: var(--color-bg-surface);
      color: var(--color-text-primary);
      box-shadow: var(--shadow-sm);
    }

    .tabs__count {
      padding: 0 var(--space-6);
      border-radius: var(--radius-full);
      background: var(--color-bg-muted);
      font: var(--font-caption-md);
      color: var(--color-text-secondary);
    }

    .tabs__tab:disabled {
      opacity: 0.5;
      cursor: not-allowed;
    }
  `,
})
export class Tabs {
  /** Accessible name of the tab list. */
  readonly label = input.required<string>();
  readonly panelId = input<string | null>(null);
  readonly value = model<string | null>(null);

  protected readonly tabs = contentChildren(Tab);
  private readonly buttons = viewChildren<ElementRef<HTMLButtonElement>>('tabButton');
  private readonly idPrefix = `tabs-${++nextId}`;

  /** The selected tab, or the first one when nothing is selected, gets the focus stop. */
  protected readonly focusableValue = computed(
    () =>
      this.tabs()
        .find((tab) => tab.value() === this.value())
        ?.value() ??
      this.tabs()[0]?.value() ??
      null,
  );

  tabId(value: string): string {
    return `${this.idPrefix}-${value}`;
  }

  protected select(value: string): void {
    this.value.set(value);
  }

  protected onKeydown(event: KeyboardEvent, index: number): void {
    const enabled = this.tabs()
      .map((tab, position) => ({ tab, position }))
      .filter(({ tab }) => !tab.disabled());
    const current = enabled.findIndex(({ position }) => position === index);
    let target: number | null = null;

    switch (event.key) {
      case 'ArrowRight':
        target = (current + 1) % enabled.length;
        break;
      case 'ArrowLeft':
        target = (current - 1 + enabled.length) % enabled.length;
        break;
      case 'Home':
        target = 0;
        break;
      case 'End':
        target = enabled.length - 1;
        break;
    }

    if (target === null) {
      return;
    }
    event.preventDefault();
    const { tab, position } = enabled[target]!;
    this.select(tab.value());
    this.buttons()[position]?.nativeElement.focus();
  }
}
