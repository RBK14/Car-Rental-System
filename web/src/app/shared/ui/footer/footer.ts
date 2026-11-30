import { Component, input } from '@angular/core';
import { Logo } from '../logo/logo';

/**
 * Footer of the customer area ("Footer" in Figma): logo with a description, link columns (`app-footer-column`,
 * projected) and the bottom line (slot `[footerBottom]`).
 */
@Component({
  selector: 'app-footer',
  imports: [Logo],
  template: `
    <img class="footer__glow" src="images/auth-glow.svg" alt="" width="1000" height="900" />
    <div class="footer__inner container">
      <div class="footer__top">
        <div class="footer__brand">
          <app-logo />
          <p class="footer__description">{{ description() }}</p>
        </div>
        <div class="footer__columns"><ng-content select="app-footer-column" /></div>
      </div>
      <div class="footer__divider"></div>
      <div class="footer__bottom"><ng-content select="[footerBottom]" /></div>
    </div>
  `,
  styles: `
    :host {
      position: relative;
      display: block;
      overflow: hidden;
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
    }

    /* The green glow of the sign-in brand panel and the home page hero, behind the logo. */
    .footer__glow {
      position: absolute;
      top: -300px;
      left: -200px;
      width: 1000px;
      max-width: none;
      height: 900px;
      pointer-events: none;
    }

    .footer__inner {
      position: relative;
      display: flex;
      flex-direction: column;
      gap: var(--space-32);
      padding-block: var(--space-48) var(--space-32);
    }

    .footer__top {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: var(--space-40);
    }

    .footer__brand {
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      max-width: 320px;
    }

    .footer__description {
      font: var(--font-body-sm);
      color: var(--color-text-inverse-muted);
    }

    .footer__columns {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-64);
    }

    .footer__divider {
      height: 1px;
      background: var(--color-bg-inverse-elevated);
    }

    .footer__bottom {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: var(--space-16);
      font: var(--font-caption-md);
      color: var(--color-text-inverse-muted);
    }
  `,
})
export class Footer {
  readonly description = input.required<string>();
}

/** Column of footer links: an overline title and projected links or lines. */
@Component({
  selector: 'app-footer-column',
  template: `
    <h2 class="footer-column__title">{{ title() }}</h2>
    <ul class="footer-column__list" role="list">
      <ng-content />
    </ul>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
    }

    .footer-column__title {
      font: var(--font-overline);
      letter-spacing: var(--tracking-overline);
      text-transform: uppercase;
      color: var(--color-text-inverse-muted);
    }

    .footer-column__list {
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      font: var(--font-body-sm-medium);
      color: var(--color-text-inverse);
    }
  `,
})
export class FooterColumn {
  readonly title = input.required<string>();
}
