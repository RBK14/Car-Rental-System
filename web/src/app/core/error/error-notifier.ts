import { inject, Injectable } from '@angular/core';
import { ToastService } from '@shared/ui/toast/toast';

/** Shows error messages to the user: as toasts of the design system (also announced to screen readers). */
@Injectable({ providedIn: 'root', useFactory: () => new ToastErrorNotifier() })
export abstract class ErrorNotifier {
  abstract error(message: string): void;
}

export class ToastErrorNotifier extends ErrorNotifier {
  private readonly toasts = inject(ToastService);

  override error(message: string): void {
    this.toasts.error(message);
  }
}
