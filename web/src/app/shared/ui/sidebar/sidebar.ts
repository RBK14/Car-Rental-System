import { Component, inject, input, type OnInit } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';
import { Logo } from '../logo/logo';

/**
 * Side menu of the panel ("Sidebar" in Figma): logo with the "PANEL" tag, sections (`app-side-nav-section`) and the
 * user card at the bottom (slot `[sidebarFooter]`).
 */
@Component({
  selector: 'app-sidebar',
  imports: [Logo, RouterLink, TranslocoPipe],
  template: `
    <div class="sidebar__brand">
      <a class="sidebar__home" [routerLink]="homeLink()"><app-logo /></a>
      <span class="sidebar__tag">{{ 'ui.sidebar.tag' | transloco }}</span>
    </div>
    <nav class="sidebar__nav" [attr.aria-label]="label()"><ng-content /></nav>
    <div class="sidebar__footer"><ng-content select="[sidebarFooter]" /></div>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
      width: var(--sidebar-width);
      height: 100%;
      padding: var(--space-24) var(--space-16);
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
      overflow-y: auto;
    }

    .sidebar__brand {
      display: flex;
      align-items: center;
      gap: var(--space-10);
      padding: 0 var(--space-8) var(--space-24);
    }

    .sidebar__home {
      display: inline-flex;
      text-decoration: none;
      border-radius: var(--radius-sm);
    }

    .sidebar__tag {
      padding: var(--space-2) var(--space-8);
      border-radius: var(--radius-sm);
      background: var(--color-bg-inverse-elevated);
      font: var(--font-overline);
      letter-spacing: var(--tracking-overline);
      text-transform: uppercase;
      color: var(--color-icon-brand);
    }

    .sidebar__nav {
      display: flex;
      flex: 1 1 auto;
      flex-direction: column;
      gap: var(--space-4);
    }

    .sidebar__footer {
      padding-top: var(--space-16);
    }
  `,
})
export class Sidebar {
  readonly label = input.required<string>();
  readonly homeLink = input<string>('/');
}

/** Section of the side menu with an overline label and projected items. */
@Component({
  selector: 'app-side-nav-section',
  template: `
    <h2 class="section__label">{{ label() }}</h2>
    <ul class="section__list" role="list">
      <ng-content />
    </ul>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
    }

    .section__label {
      padding: var(--space-16) var(--space-12) var(--space-8);
      font: var(--font-overline);
      letter-spacing: var(--tracking-overline);
      text-transform: uppercase;
      color: var(--color-text-inverse-muted);
      opacity: 0.7;
    }

    .section__list {
      display: flex;
      flex-direction: column;
      gap: var(--space-4);
    }
  `,
})
export class SideNavSection {
  readonly label = input.required<string>();
}

/**
 * Item of the side menu ("Side Nav Item" in Figma): icon, label and an optional counter; active when its
 * `routerLink` matches the URL.
 */
@Component({
  selector: 'a[app-side-nav-item]',
  imports: [Icon],
  hostDirectives: [RouterLinkActive],
  template: `
    <app-icon [name]="icon()" [size]="20" />
    <span class="item__label"><ng-content /></span>
    @if (count() !== null) {
      <span class="item__count">{{ count() }}</span>
    }
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      padding: var(--space-10) var(--space-12);
      border-radius: var(--radius-md);
      color: var(--color-icon-inverse-muted);
      text-decoration: none;
    }

    :host(:hover) {
      background: var(--color-bg-inverse-subtle-hover);
    }

    :host(.is-active) {
      background: var(--color-bg-inverse-elevated);
      color: var(--color-icon-brand);
    }

    .item__label {
      flex: 1 1 auto;
      font: var(--font-body-sm-semibold);
      color: var(--color-text-inverse-muted);
    }

    :host(.is-active) .item__label {
      color: var(--color-text-inverse);
    }

    .item__count {
      padding: var(--space-2) var(--space-8);
      border-radius: var(--radius-full);
      background: var(--color-bg-inverse-elevated);
      font: var(--font-caption-md);
      color: var(--color-text-inverse-muted);
    }

    :host(.is-active) .item__count {
      background: var(--color-bg-brand);
      color: var(--color-text-inverse);
    }
  `,
})
export class SideNavItem implements OnInit {
  readonly icon = input.required<IconName>();
  readonly count = input<number | null>(null);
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
