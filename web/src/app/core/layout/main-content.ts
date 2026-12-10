import { Directive, ElementRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

/** Id of the main content, the target of the skip link of every layout. */
export const MAIN_CONTENT_ID = 'main-content';

/**
 * The `<main>` of a layout: target of the skip link and, after each navigation within the app, the element that gets
 * the focus, so screen reader and keyboard users start reading the new page (WN-08).
 */
@Directive({
  selector: 'main[appMainContent]',
  host: { id: 'main-content', tabindex: '-1', class: 'main-content' },
})
export class MainContent {
  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const router = inject(Router);
    // Only the first load of the app keeps the browser's focus. A layout created later (e.g. the panel after logging
    // in) is created during a navigation, and its <main> must take the focus when that navigation ends.
    let first = !router.navigated;
    router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        if (first) {
          first = false;
          return;
        }
        element.focus({ preventScroll: true });
      });
  }
}
