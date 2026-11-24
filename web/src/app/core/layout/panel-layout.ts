import { Component, computed, inject, LOCALE_ID } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { countStaffReservationsResource } from '@api/generated/reservations/reservations.resource';
import { TranslocoPipe } from '@jsverse/transloco';
import { Avatar } from '@shared/ui/avatar/avatar';
import { IconButton } from '@shared/ui/icon-button/icon-button';
import { SideNavItem, SideNavSection, Sidebar } from '@shared/ui/sidebar/sidebar';
import { Topbar } from '@shared/ui/topbar/topbar';
import { formatBusinessDate } from '@shared/util/dates/business-time';
import { AuthStore } from '../auth/auth-store';
import { AppPaths } from '../config/app-paths';
import { PanelPaths } from '../config/panel-paths';
import { MainContent } from './main-content';
import { filter } from 'rxjs';
import { RoleLabelPipe } from './role-label';
import { SkipLink } from './skip-link';

/**
 * Layout of the staff and administrator panel: sidebar (the Administration section only for administrators) and
 * topbar with today's date and the user.
 */
@Component({
  selector: 'app-panel-layout',
  imports: [
    Avatar,
    IconButton,
    MainContent,
    RoleLabelPipe,
    RouterLink,
    RouterOutlet,
    SideNavItem,
    SideNavSection,
    Sidebar,
    SkipLink,
    Topbar,
    TranslocoPipe,
  ],
  template: `
    <app-skip-link />
    <app-sidebar
      class="panel__sidebar"
      [label]="'layout.panel.navLabel' | transloco"
      [homeLink]="paths.dashboard"
    >
      <app-side-nav-section [label]="'layout.panel.operations' | transloco">
        <li>
          <a app-side-nav-item icon="dashboard" [routerLink]="paths.dashboard" [exact]="true">
            {{ 'layout.panel.dashboard' | transloco }}
          </a>
        </li>
        <li>
          <a app-side-nav-item icon="clipboard" [routerLink]="paths.reservations">
            {{ 'layout.panel.reservations' | transloco }}
          </a>
        </li>
        <li>
          <a app-side-nav-item icon="key" [routerLink]="paths.issues" [count]="toIssue()">{{
            'layout.panel.issues' | transloco
          }}</a>
        </li>
        <li>
          <a
            app-side-nav-item
            icon="rotate-ccw"
            [routerLink]="paths.returns"
            [count]="toReturn()"
            >{{ 'layout.panel.returns' | transloco }}</a
          >
        </li>
      </app-side-nav-section>
      <app-side-nav-section [label]="'layout.panel.fleet' | transloco">
        <li>
          <a app-side-nav-item icon="car" [routerLink]="paths.cars">{{
            'layout.panel.cars' | transloco
          }}</a>
        </li>
        <li>
          <a app-side-nav-item icon="wrench" [routerLink]="paths.fleet">{{
            'layout.panel.fleetManagement' | transloco
          }}</a>
        </li>
      </app-side-nav-section>
      <app-side-nav-section [label]="'layout.panel.customers' | transloco">
        <li>
          <a app-side-nav-item icon="users" [routerLink]="paths.customers">{{
            'layout.panel.customers' | transloco
          }}</a>
        </li>
      </app-side-nav-section>
      @if (auth.isAdmin()) {
        <app-side-nav-section [label]="'layout.panel.administration' | transloco">
          <li>
            <a app-side-nav-item icon="tag" [routerLink]="paths.categories">{{
              'layout.panel.categories' | transloco
            }}</a>
          </li>
          <li>
            <a app-side-nav-item icon="layers" [routerLink]="paths.dictionaries">
              {{ 'layout.panel.dictionaries' | transloco }}
            </a>
          </li>
          <li>
            <a app-side-nav-item icon="shield" [routerLink]="paths.users">{{
              'layout.panel.users' | transloco
            }}</a>
          </li>
        </app-side-nav-section>
      }
      @if (auth.user(); as user) {
        <div sidebarFooter class="panel__user">
          <app-avatar [name]="user.fullName" size="md" />
          <span class="panel__user-name">
            <span class="panel__user-full-name">{{ user.fullName }}</span>
            <span class="panel__user-role">{{ user.roles | roleLabel }}</span>
          </span>
          <button app-icon-button type="button" icon="logout" variant="inverse" (click)="logout()">
            {{ 'layout.userMenu.logout' | transloco }}
          </button>
        </div>
      }
    </app-sidebar>
    <div class="panel__main">
      <app-topbar>
        <span topbarStart class="panel__today">{{ today }}</span>
        @if (auth.user(); as user) {
          <span topbarEnd class="panel__topbar-user">
            <span class="panel__topbar-name">
              <span class="panel__topbar-full-name">{{ user.fullName }}</span>
              <span class="panel__topbar-role">{{ user.roles | roleLabel }}</span>
            </span>
            <app-avatar [name]="user.fullName" size="md" />
          </span>
        }
      </app-topbar>
      <main appMainContent class="panel__content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: var(--sidebar-width) minmax(0, 1fr);
      min-height: 100vh;
      background: var(--color-bg-canvas);
    }

    .panel__sidebar {
      position: sticky;
      top: 0;
      height: 100vh;
    }

    .panel__user {
      display: flex;
      align-items: center;
      gap: var(--space-12);
      padding: var(--space-12);
      border-radius: var(--radius-md);
      background: var(--color-bg-inverse-elevated);
    }

    .panel__user-name,
    .panel__topbar-name {
      display: flex;
      flex: 1 1 auto;
      flex-direction: column;
      min-width: 0;
    }

    .panel__user-full-name {
      font: var(--font-body-sm-semibold);
      color: var(--color-text-inverse);
    }

    .panel__user-role {
      font: var(--font-caption-md);
      color: var(--color-text-inverse-muted);
    }

    .panel__main {
      display: flex;
      flex-direction: column;
      min-width: 0;
    }

    .panel__today {
      display: inline-block;
    }

    .panel__today::first-letter {
      text-transform: uppercase;
    }

    .panel__topbar-user {
      display: flex;
      align-items: center;
      gap: var(--space-10);
    }

    .panel__topbar-name {
      align-items: flex-end;
    }

    .panel__topbar-full-name {
      font: var(--font-body-sm-semibold);
      color: var(--color-text-primary);
    }

    .panel__topbar-role {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .panel__content {
      flex: 1 1 auto;
      padding: var(--space-32);
      outline: none;
    }
  `,
})
export class PanelLayout {
  protected readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  protected readonly paths = PanelPaths;

  /** Today in the business time zone, e.g. "poniedziałek, 16 listopada 2026". */
  protected readonly today = formatBusinessDate(new Date(), 'EEEE, d MMMM y', inject(LOCALE_ID));

  /** Cars to issue and to take back, next to the menu items (CRS-22); read again after every navigation. */
  private readonly counts = countStaffReservationsResource();
  protected readonly toIssue = computed(() =>
    this.counts.hasValue() ? (this.counts.value()?.toIssue ?? null) : null,
  );
  protected readonly toReturn = computed(() =>
    this.counts.hasValue() ? (this.counts.value()?.toReturn ?? null) : null,
  );

  constructor() {
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.counts.reload());
  }

  protected async logout(): Promise<void> {
    await this.auth.logout();
    await this.router.navigateByUrl(AppPaths.login);
  }
}
