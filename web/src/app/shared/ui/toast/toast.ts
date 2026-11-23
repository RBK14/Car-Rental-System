import { LiveAnnouncer } from '@angular/cdk/a11y';
import { Component, inject, Injectable, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { IconButton } from '../icon-button/icon-button';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

export type ToastTone = 'success' | 'info' | 'warning' | 'danger';

export interface Toast {
  readonly id: number;
  readonly tone: ToastTone;
  readonly message: string;
}

const DURATION_MS = 6000;

/**
 * Short notifications in the corner of the screen. Each message is also announced to screen readers (errors
 * assertively). Shown by `app-toast-outlet` in the root component.
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly announcer = inject(LiveAnnouncer);
  private readonly items = signal<readonly Toast[]>([]);
  private lastId = 0;

  readonly toasts = this.items.asReadonly();

  show(message: string, tone: ToastTone = 'info'): void {
    const toast: Toast = { id: ++this.lastId, tone, message };
    this.items.update((items) => [...items, toast]);
    void this.announcer.announce(message, tone === 'danger' ? 'assertive' : 'polite');
    setTimeout(() => this.dismiss(toast.id), DURATION_MS);
  }

  success(message: string): void {
    this.show(message, 'success');
  }

  error(message: string): void {
    this.show(message, 'danger');
  }

  dismiss(id: number): void {
    this.items.update((items) => items.filter((toast) => toast.id !== id));
  }
}

const ICONS: Record<ToastTone, IconName> = {
  success: 'check-circle',
  info: 'info',
  warning: 'alert',
  danger: 'alert',
};

/** Renders the toasts of `ToastService`. The live announcer already reads them, so the region is not live. */
@Component({
  selector: 'app-toast-outlet',
  imports: [Icon, IconButton, TranslocoPipe],
  template: `
    @for (toast of service.toasts(); track toast.id) {
      <div class="toast" [class]="'toast--' + toast.tone">
        <app-icon class="toast__icon" [name]="icons[toast.tone]" [size]="20" />
        <p class="toast__message">{{ toast.message }}</p>
        <button
          app-icon-button
          type="button"
          icon="x"
          variant="inverse"
          (click)="service.dismiss(toast.id)"
        >
          {{ 'common.close' | transloco }}
        </button>
      </div>
    }
  `,
  styles: `
    :host {
      position: fixed;
      right: var(--space-24);
      bottom: var(--space-24);
      z-index: var(--z-toast);
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      max-width: min(420px, calc(100vw - 2 * var(--space-24)));
    }

    .toast {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      padding: var(--space-12) var(--space-12) var(--space-12) var(--space-16);
      border-radius: var(--radius-md);
      background: var(--color-bg-inverse);
      box-shadow: var(--shadow-lg);
      color: var(--color-text-inverse);
    }

    .toast__message {
      flex: 1 1 auto;
      font: var(--font-body-sm-medium);
    }

    .toast--success .toast__icon {
      color: var(--color-dot-success);
    }

    .toast--info .toast__icon {
      color: var(--color-dot-info);
    }

    .toast--warning .toast__icon {
      color: var(--color-dot-warning);
    }

    .toast--danger .toast__icon {
      color: var(--color-dot-danger);
    }
  `,
})
export class ToastOutlet {
  protected readonly service = inject(ToastService);
  protected readonly icons = ICONS;
}
