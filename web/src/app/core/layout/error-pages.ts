import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '@shared/ui/button/button';
import { EmptyState } from '@shared/ui/states/states';
import { AuthStore } from '../auth/auth-store';
import { homePathFor } from '../auth/guards';

/** 404: no route matches the URL. */
@Component({
  selector: 'app-not-found-page',
  imports: [Button, EmptyState, RouterLink, TranslocoPipe],
  template: `
    <app-empty-state
      icon="search"
      [title]="'layout.notFound.title' | transloco"
      [description]="'layout.notFound.description' | transloco"
    >
      <a app-button [routerLink]="home()">{{ 'layout.backHome' | transloco }}</a>
    </app-empty-state>
  `,
  styles: `
    :host {
      display: block;
      padding-block: var(--space-64);
    }
  `,
})
export class NotFoundPage {
  private readonly auth = inject(AuthStore);
  protected readonly home = () => homePathFor(this.auth);
}

/** 403: the user is signed in but the role does not allow the page (also after a 403 from the API). */
@Component({
  selector: 'app-forbidden-page',
  imports: [Button, EmptyState, RouterLink, TranslocoPipe],
  template: `
    <app-empty-state
      icon="lock"
      [title]="'layout.forbidden.title' | transloco"
      [description]="'layout.forbidden.description' | transloco"
    >
      <a app-button [routerLink]="home()">{{ 'layout.backHome' | transloco }}</a>
    </app-empty-state>
  `,
  styles: `
    :host {
      display: block;
      padding-block: var(--space-64);
    }
  `,
})
export class ForbiddenPage {
  private readonly auth = inject(AuthStore);
  protected readonly home = () => homePathFor(this.auth);
}
