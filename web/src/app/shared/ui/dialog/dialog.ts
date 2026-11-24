import { DialogRef } from '@angular/cdk/dialog';
import { Component, inject, input } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { IconButton } from '../icon-button/icon-button';

/**
 * Header of a dialog ("Dialog Header" in Figma): title, description and the close button. The title has the id given
 * to the dialog's `ariaLabelledBy`.
 */
@Component({
  selector: 'app-dialog-header',
  imports: [IconButton, TranslocoPipe],
  template: `
    <div class="dialog-header__text">
      <h2 class="dialog-header__title" [id]="titleId()">{{ title() }}</h2>
      @if (subtitle(); as text) {
        <p class="dialog-header__subtitle">{{ text }}</p>
      }
    </div>
    @if (dialogRef) {
      <button app-icon-button type="button" icon="x" variant="ghost" (click)="dialogRef.close()">
        {{ 'common.close' | transloco }}
      </button>
    }
  `,
  styles: `
    :host {
      display: flex;
      align-items: flex-start;
      gap: var(--space-16);
      padding: var(--space-20) var(--space-24);
      border-bottom: 1px solid var(--color-border-default);
    }

    .dialog-header__text {
      display: flex;
      flex: 1 1 auto;
      flex-direction: column;
      gap: var(--space-4);
    }

    .dialog-header__title {
      font: var(--font-h4);
      letter-spacing: var(--tracking-h4);
      color: var(--color-text-primary);
    }

    .dialog-header__subtitle {
      font: var(--font-body-sm);
      color: var(--color-text-tertiary);
    }
  `,
})
export class DialogHeader {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);
  readonly titleId = input('dialog-title');

  protected readonly dialogRef = inject(DialogRef, { optional: true });
}

/** Content area of a dialog, between the header and the footer. */
@Component({
  selector: 'app-dialog-body',
  template: `<ng-content />`,
  styles: `
    :host {
      display: block;
      padding: var(--space-24);
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }
  `,
})
export class DialogBody {}

/** Footer of a dialog with the actions ("Dialog Footer" in Figma), projected. */
@Component({
  selector: 'app-dialog-footer',
  template: `<ng-content />`,
  styles: `
    :host {
      display: flex;
      justify-content: flex-end;
      gap: var(--space-12);
      padding: var(--space-16) var(--space-24);
      border-top: 1px solid var(--color-border-default);
      background: var(--color-bg-canvas);
    }
  `,
})
export class DialogFooter {}
