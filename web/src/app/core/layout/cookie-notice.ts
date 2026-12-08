import { DOCUMENT } from '@angular/common';
import { Component, ElementRef, inject, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { Button } from '@shared/ui/button/button';
import { Icon } from '@shared/ui/icon/icon';
import { MAIN_CONTENT_ID } from './main-content';

/** Where the acknowledgement is kept. A new version shows the notice again, e.g. after new cookies are added. */
export const COOKIE_NOTICE_STORAGE_KEY = 'crs.cookieNotice';
export const COOKIE_NOTICE_VERSION = '1';

/**
 * Information about cookies, shown at the bottom of the screen until the user acknowledges it. The application uses
 * only the session cookie of the backend, which is strictly necessary, so there is nothing to consent to: the notice
 * informs and is closed with "Rozumiem" (or Escape). If non-essential cookies or storage are ever added, this has to
 * become a choice (accept / reject) that is made before they are set, with a new `COOKIE_NOTICE_VERSION`.
 *
 * The notice is not modal: it does not take the focus or block the page. Closing it from the keyboard moves the focus
 * to the main content, so it is not lost with the removed button.
 */
@Component({
  selector: 'app-cookie-notice',
  imports: [Button, Icon, TranslocoPipe],
  // Escape from the notice's button closes it like "Rozumiem".
  host: { '(keydown.escape)': 'visible() && acknowledge()' },
  template: `
    @if (visible()) {
      <section
        class="cookie-notice"
        aria-labelledby="cookie-notice-title"
        aria-describedby="cookie-notice-text"
      >
        <app-icon class="cookie-notice__icon" name="shield" [size]="20" />
        <div class="cookie-notice__text">
          <h2 id="cookie-notice-title" class="cookie-notice__title">
            {{ 'layout.cookieNotice.title' | transloco }}
          </h2>
          <p id="cookie-notice-text" class="cookie-notice__body">
            {{ 'layout.cookieNotice.text' | transloco }}
          </p>
        </div>
        <button
          app-button
          class="cookie-notice__action"
          type="button"
          size="sm"
          (click)="acknowledge()"
        >
          {{ 'layout.cookieNotice.acknowledge' | transloco }}
        </button>
      </section>
    }
  `,
  styles: `
    :host {
      position: fixed;
      bottom: var(--space-24);
      left: var(--space-24);
      z-index: var(--z-cookie-notice);
      max-width: min(560px, calc(100vw - 2 * var(--space-24)));
    }

    .cookie-notice {
      display: flex;
      align-items: flex-start;
      gap: var(--space-12);
      padding: var(--space-16) var(--space-20);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-lg);
      color: var(--color-text-primary);
    }

    .cookie-notice__icon {
      flex: none;
      color: var(--color-text-brand);
    }

    .cookie-notice__text {
      display: flex;
      flex: 1 1 auto;
      flex-direction: column;
      gap: var(--space-4);
    }

    .cookie-notice__title {
      font: var(--font-body-md-semibold);
    }

    .cookie-notice__body {
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }

    .cookie-notice__action {
      flex: none;
      align-self: center;
    }

    @media (width < 768px) {
      :host {
        right: var(--space-16);
        bottom: var(--space-16);
        left: var(--space-16);
        max-width: none;
      }

      .cookie-notice {
        flex-wrap: wrap;
      }

      .cookie-notice__text {
        flex-basis: calc(100% - 20px - var(--space-12));
      }

      .cookie-notice__action {
        width: 100%;
      }
    }
  `,
})
export class CookieNotice {
  private readonly document = inject(DOCUMENT);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly visible = signal(!this.isAcknowledged());

  protected acknowledge(): void {
    const hadFocus = this.host.contains(this.document.activeElement);
    this.visible.set(false);
    this.store();
    if (hadFocus) {
      this.document.getElementById(MAIN_CONTENT_ID)?.focus({ preventScroll: true });
    }
  }

  private isAcknowledged(): boolean {
    try {
      return this.storage()?.getItem(COOKIE_NOTICE_STORAGE_KEY) === COOKIE_NOTICE_VERSION;
    } catch {
      // Storage blocked by the browser: show the notice; it then lasts until the page is reloaded.
      return false;
    }
  }

  private store(): void {
    try {
      this.storage()?.setItem(COOKIE_NOTICE_STORAGE_KEY, COOKIE_NOTICE_VERSION);
    } catch {
      // Storage blocked or full: the notice is closed for this visit only.
    }
  }

  private storage(): Storage | undefined {
    return this.document.defaultView?.localStorage;
  }
}
