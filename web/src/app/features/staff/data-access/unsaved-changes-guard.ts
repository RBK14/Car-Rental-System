import { inject } from '@angular/core';
import type { CanDeactivateFn } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';

/** A page that may hold changes the user has not saved. */
export interface HasUnsavedChanges {
  hasUnsavedChanges(): boolean;
}

/** Asks before leaving a form with unsaved changes. */
export const unsavedChangesGuard: CanDeactivateFn<HasUnsavedChanges> = (page) => {
  if (!page.hasUnsavedChanges()) {
    return true;
  }
  const transloco = inject(TranslocoService);
  return inject(ConfirmDialog).open({
    title: transloco.translate('common.unsavedChanges.title'),
    message: transloco.translate('common.unsavedChanges.message'),
    confirmLabel: transloco.translate('common.unsavedChanges.leave'),
    cancelLabel: transloco.translate('common.unsavedChanges.stay'),
    tone: 'danger',
  });
};
