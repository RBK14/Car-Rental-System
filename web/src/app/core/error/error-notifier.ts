import { Injectable } from '@angular/core';

/**
 * Shows error messages to the user. Until the toasts of the design system exist (stage 2 of the plan) the messages
 * only go to the console; the toast service will be provided in its place.
 */
@Injectable({ providedIn: 'root', useFactory: () => new ConsoleErrorNotifier() })
export abstract class ErrorNotifier {
  abstract error(message: string): void;
}

export class ConsoleErrorNotifier extends ErrorNotifier {
  override error(message: string): void {
    console.error(message);
  }
}
