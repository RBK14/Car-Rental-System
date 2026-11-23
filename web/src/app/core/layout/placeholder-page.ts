import { Component, inject, input } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { EmptyState } from '@shared/ui/states/states';

/**
 * Screen of the route map that its feature task has not built yet. Shows the route's title and the task that will
 * build it (route data `task`), so every route of the skeleton can be opened and checked with its guard and layout.
 */
@Component({
  selector: 'app-placeholder-page',
  imports: [EmptyState, TranslocoPipe],
  template: `
    <app-empty-state
      icon="wrench"
      [title]="title | transloco"
      [description]="'layout.placeholder.description' | transloco: { task: task() }"
    />
  `,
  styles: `
    :host {
      display: block;
      padding-block: var(--space-48);
    }
  `,
})
export class PlaceholderPage {
  /** Board task that builds the screen (route data, bound by `withComponentInputBinding`). */
  readonly task = input('');

  protected readonly title = inject(ActivatedRoute).snapshot.title ?? 'app.name';
}
