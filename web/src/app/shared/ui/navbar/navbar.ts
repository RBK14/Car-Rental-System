import { Component, inject, input, type OnInit } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { Logo } from '../logo/logo';

/**
 * Top navigation of the customer area ("Navbar" in Figma): logo linking home, links (`a[app-nav-link]`, slot
 * `[navLinks]`) and the right part (sign-in button or user menu, slot `[navActions]`). The Guest and User variants
 * are what the layout projects.
 */
@Component({
  selector: 'app-navbar',
  imports: [Logo, RouterLink],
  template: `
    <div class="navbar__inner container">
      <div class="navbar__left">
        <a class="navbar__home" [routerLink]="homeLink()"><app-logo /></a>
        <nav class="navbar__links" [attr.aria-label]="label()">
          <ng-content select="[navLinks]" />
        </nav>
      </div>
      <div class="navbar__right">
        <ng-content select="[navActions]" />
      </div>
    </div>
  `,
  styles: `
    :host {
      display: block;
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
    }

    .navbar__inner {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-24);
      height: var(--navbar-height);
    }

    .navbar__left {
      display: flex;
      align-items: center;
      gap: var(--space-64);
      min-width: 0;
    }

    .navbar__home {
      display: inline-flex;
      text-decoration: none;
      border-radius: var(--radius-sm);
    }

    .navbar__links {
      display: flex;
      align-items: center;
      gap: var(--space-40);
    }

    .navbar__right {
      display: flex;
      align-items: center;
      flex-shrink: 0;
      gap: var(--space-16);
    }

    @media (width < 960px) {
      .navbar__left {
        gap: var(--space-24);
      }

      .navbar__links {
        gap: var(--space-16);
      }
    }

    /* On narrow screens the links scroll sideways in their own area instead of running under the actions. */
    @media (width < 768px) {
      .navbar__inner {
        gap: var(--space-16);
      }

      .navbar__left {
        gap: var(--space-16);
      }

      .navbar__links {
        min-width: 0;
        overflow-x: auto;
        scrollbar-width: none;
      }
    }
  `,
})
export class Navbar {
  /** Accessible name of the link list. */
  readonly label = input.required<string>();
  readonly homeLink = input<string>('/');
}

/**
 * Link of the navbar ("Nav Link" in Figma). Active (indicator, `aria-current="page"`) when its `routerLink` matches
 * the current URL.
 */
@Component({
  selector: 'a[app-nav-link]',
  template: `<ng-content />`,
  hostDirectives: [RouterLinkActive],
  styles: `
    :host {
      position: relative;
      display: inline-flex;
      align-items: center;
      height: var(--navbar-height);
      font: var(--font-body-md-medium);
      color: var(--color-text-inverse-muted);
      text-decoration: none;
      white-space: nowrap;
    }

    :host(:hover) {
      color: var(--color-text-inverse);
    }

    :host(.is-active) {
      font: var(--font-body-md-semibold);
      color: var(--color-text-inverse);
    }

    :host(.is-active)::after {
      content: '';
      position: absolute;
      inset: auto 0 0;
      height: 3px;
      border-radius: var(--radius-xs);
      background: var(--color-bg-brand);
    }
  `,
})
export class NavLink implements OnInit {
  /** Active only on exactly this URL (e.g. the home page), not on its children. */
  readonly exact = input(false);

  private readonly active = inject(RouterLinkActive, { self: true });

  constructor() {
    this.active.routerLinkActive = 'is-active';
    this.active.ariaCurrentWhenActive = 'page';
  }

  ngOnInit(): void {
    this.active.routerLinkActiveOptions = { exact: this.exact() };
  }
}
