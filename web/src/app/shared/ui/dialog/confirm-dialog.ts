import { Dialog, DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { Component, inject, Injectable } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { Button } from '../button/button';
import { DialogBody, DialogFooter, DialogHeader } from './dialog';

export interface ConfirmOptions {
  readonly title: string;
  readonly message: string;
  /** Text of the confirm button; defaults to "Zatwierdź". */
  readonly confirmLabel?: string;
  /** Text of the cancel button; defaults to "Anuluj". */
  readonly cancelLabel?: string;
  /** `danger` for irreversible operations (cancelling a reservation, deleting). */
  readonly tone?: 'default' | 'danger';
}

@Component({
  selector: 'app-confirm-dialog',
  imports: [Button, DialogBody, DialogFooter, DialogHeader, TranslocoPipe],
  template: `
    <app-dialog-header [title]="data.title" titleId="confirm-dialog-title" />
    <app-dialog-body>
      <p id="confirm-dialog-message">{{ data.message }}</p>
    </app-dialog-body>
    <app-dialog-footer>
      <button app-button variant="secondary" type="button" (click)="ref.close(false)">
        {{ data.cancelLabel ?? ('common.cancel' | transloco) }}
      </button>
      <button
        app-button
        type="button"
        cdkFocusInitial
        [variant]="data.tone === 'danger' ? 'danger' : 'primary'"
        (click)="ref.close(true)"
      >
        {{ data.confirmLabel ?? ('common.confirm' | transloco) }}
      </button>
    </app-dialog-footer>
  `,
})
export class ConfirmDialogView {
  protected readonly data = inject<ConfirmOptions>(DIALOG_DATA);
  protected readonly ref = inject<DialogRef<boolean>>(DialogRef);
}

/** Asks the user to confirm an operation; resolves to `true` only when confirmed (Esc and the close button give `false`). */
@Injectable({ providedIn: 'root' })
export class ConfirmDialog {
  private readonly dialog = inject(Dialog);

  async open(options: ConfirmOptions): Promise<boolean> {
    const ref = this.dialog.open<boolean, ConfirmOptions>(ConfirmDialogView, {
      data: options,
      role: 'alertdialog',
      ariaLabelledBy: 'confirm-dialog-title',
      ariaDescribedBy: 'confirm-dialog-message',
      panelClass: 'app-dialog-panel',
      backdropClass: 'app-dialog-backdrop',
      width: '560px',
      maxWidth: 'calc(100vw - 32px)',
      autoFocus: 'first-tabbable',
    });
    return (await firstValueFrom(ref.closed)) === true;
  }
}
