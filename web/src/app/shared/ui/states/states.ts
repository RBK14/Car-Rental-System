import { Component, input, output } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '../button/button';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

/** Nothing to show yet (empty list, no results); actions are projected. */
@Component({
  selector: 'app-empty-state',
  imports: [Icon],
  template: `
    <span class="state__icon"><app-icon [name]="icon()" [size]="24" /></span>
    <h2 class="state__title">{{ title() }}</h2>
    @if (description(); as text) {
      <p class="state__description">{{ text }}</p>
    }
    <div class="state__actions"><ng-content /></div>
  `,
  styleUrl: './states.scss',
})
export class EmptyState {
  readonly title = input.required<string>();
  readonly description = input<string | null>(null);
  readonly icon = input<IconName>('search');
}

/** Loading failed: a message and "Spróbuj ponownie". */
@Component({
  selector: 'app-error-state',
  imports: [Button, Icon, TranslocoPipe],
  template: `
    <span class="state__icon state__icon--danger"><app-icon name="alert" [size]="24" /></span>
    <h2 class="state__title">{{ title() ?? ('ui.errorState.title' | transloco) }}</h2>
    <p class="state__description">{{ message() ?? ('ui.errorState.message' | transloco) }}</p>
    <div class="state__actions">
      <button app-button variant="secondary" type="button" (click)="retry.emit()">
        <app-icon name="rotate-ccw" [size]="18" />
        {{ 'ui.errorState.retry' | transloco }}
      </button>
    </div>
  `,
  host: { role: 'alert' },
  styleUrl: './states.scss',
})
export class ErrorState {
  readonly title = input<string | null>(null);
  readonly message = input<string | null>(null);
  readonly retry = output();
}
