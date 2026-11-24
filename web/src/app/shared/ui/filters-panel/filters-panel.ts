import { Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';

/**
 * Container of list filters ("Filters Panel" in Figma): heading with "Wyczyść", the filters projected by the page and
 * the apply button. The panel is a `<form>` part of the page, so the apply button submits it.
 */
@Component({
  selector: 'app-filters-panel',
  imports: [Button, Icon, TranslocoPipe],
  template: `
    <div class="filters__head">
      <h2 class="filters__title">
        <app-icon name="sliders" [size]="18" />
        {{ title() ?? ('ui.filtersPanel.title' | transloco) }}
      </h2>
      <button app-button variant="ghost" size="sm" type="button" (click)="cleared.emit()">
        {{ 'ui.filtersPanel.clear' | transloco }}
      </button>
    </div>
    <ng-content />
    @if (showApply()) {
      <button app-button variant="dark" block type="submit">
        {{ 'ui.filtersPanel.apply' | transloco }}
      </button>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-20);
      padding: var(--space-20);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-xs);
    }

    .filters__head {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .filters__title {
      display: flex;
      align-items: center;
      gap: var(--space-8);
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
      color: var(--color-text-primary);
    }
  `,
})
export class FiltersPanel {
  readonly title = input<string | null>(null);
  readonly showApply = input(true);
  readonly cleared = output();
}
