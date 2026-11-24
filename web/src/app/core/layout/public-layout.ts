import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Button } from '@shared/ui/button/button';
import { Footer, FooterColumn } from '@shared/ui/footer/footer';
import { Icon } from '@shared/ui/icon/icon';
import { Navbar, NavLink } from '@shared/ui/navbar/navbar';
import { UserMenu, type UserMenuItem } from '@shared/ui/user-menu/user-menu';
import { AuthStore } from '../auth/auth-store';
import { AppPaths } from '../config/app-paths';
import { MainContent } from './main-content';
import { RoleLabelPipe } from './role-label';
import { SkipLink } from './skip-link';

/** Layout of the public and customer area: navbar (Guest or User), the page and the footer. */
@Component({
  selector: 'app-public-layout',
  imports: [
    Button,
    Footer,
    FooterColumn,
    Icon,
    MainContent,
    Navbar,
    NavLink,
    RoleLabelPipe,
    RouterLink,
    RouterOutlet,
    SkipLink,
    TranslocoPipe,
    UserMenu,
  ],
  template: `
    <app-skip-link />
    <app-navbar [label]="'layout.public.navLabel' | transloco">
      <ng-container navLinks>
        <a app-nav-link [routerLink]="paths.cars">{{ 'layout.public.cars' | transloco }}</a>
        <a app-nav-link [routerLink]="paths.home" fragment="jak-to-dziala" [exact]="true">
          {{ 'layout.public.howItWorks' | transloco }}
        </a>
        <a app-nav-link [routerLink]="paths.myReservations">{{
          'layout.public.myReservations' | transloco
        }}</a>
      </ng-container>
      <ng-container navActions>
        @if (auth.user(); as user) {
          <app-user-menu
            [name]="user.fullName"
            [role]="user.roles | roleLabel"
            [items]="menuItems()"
            (itemSelected)="onMenuItem($event)"
          />
        } @else {
          <a app-button variant="inverse" [routerLink]="paths.login">
            <app-icon name="user" [size]="18" />
            {{ 'layout.public.login' | transloco }}
          </a>
        }
      </ng-container>
    </app-navbar>

    <main appMainContent class="public-main">
      <router-outlet />
    </main>

    <app-footer [description]="'layout.footer.description' | transloco">
      <app-footer-column [title]="'layout.footer.rental' | transloco">
        <li>
          <a [routerLink]="paths.cars">{{ 'layout.public.cars' | transloco }}</a>
        </li>
        <li>
          <a [routerLink]="paths.home" fragment="jak-to-dziala">{{
            'layout.public.howItWorks' | transloco
          }}</a>
        </li>
        <li>
          <a [routerLink]="paths.terms">{{ 'layout.footer.terms' | transloco }}</a>
        </li>
      </app-footer-column>
      <app-footer-column [title]="'layout.footer.account' | transloco">
        <li>
          <a [routerLink]="paths.myReservations">{{
            'layout.public.myReservations' | transloco
          }}</a>
        </li>
        <li>
          <a [routerLink]="paths.login">{{ 'layout.public.login' | transloco }}</a>
        </li>
        <li>
          <a [routerLink]="paths.register">{{ 'layout.footer.register' | transloco }}</a>
        </li>
      </app-footer-column>
      <app-footer-column [title]="'layout.footer.contact' | transloco">
        <li>{{ 'layout.footer.street' | transloco }}</li>
        <li>{{ 'layout.footer.city' | transloco }}</li>
        <li>
          <a [href]="'mailto:' + ('layout.footer.email' | transloco)">{{
            'layout.footer.email' | transloco
          }}</a>
        </li>
      </app-footer-column>
      <ng-container footerBottom>
        <span>{{ 'layout.footer.copyright' | transloco }}</span>
        <a [routerLink]="paths.terms">{{ 'layout.footer.termsFull' | transloco }}</a>
      </ng-container>
    </app-footer>
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      min-height: 100vh;
    }

    .public-main {
      flex: 1 1 auto;
      outline: none;
    }

    app-footer a {
      color: inherit;
      text-decoration: none;
    }

    app-footer a:hover {
      text-decoration: underline;
    }
  `,
})
export class PublicLayout {
  protected readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  protected readonly paths = AppPaths;

  private readonly transloco = inject(TranslocoService);

  protected readonly menuItems = computed<readonly UserMenuItem[]>(() => {
    const text = (key: string) => this.transloco.translate(`layout.userMenu.${key}`);
    return [
      ...(this.auth.isStaff()
        ? [{ id: 'panel', label: text('panel'), icon: 'dashboard' as const, link: AppPaths.panel }]
        : []),
      {
        id: 'reservations',
        label: text('myReservations'),
        icon: 'clipboard',
        link: AppPaths.myReservations,
      },
      { id: 'account', label: text('account'), icon: 'user', link: AppPaths.account },
      { id: 'logout', label: text('logout'), icon: 'logout' },
    ];
  });

  protected onMenuItem(id: string): void {
    if (id === 'logout') {
      void this.logout();
    }
  }

  protected async logout(): Promise<void> {
    await this.auth.logout();
    await this.router.navigateByUrl(AppPaths.home);
  }
}
