import { CdkMenu, CdkMenuItem, CdkMenuTrigger } from '@angular/cdk/menu';
import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Avatar } from '../avatar/avatar';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';

/** Item of the user menu: a link (`link`) or an action reported by `itemSelected` with its `id`. */
export interface UserMenuItem {
  readonly id: string;
  readonly label: string;
  readonly icon: IconName;
  readonly link?: string;
}

/**
 * Signed-in user with a drop-down menu (User variant of the Navbar in Figma). The menu renders its items itself
 * (CDK Menu items must live inside the menu), so they are passed as data. CDK Menu handles the keyboard and focus.
 */
@Component({
  selector: 'app-user-menu',
  imports: [Avatar, CdkMenu, CdkMenuItem, CdkMenuTrigger, Icon, RouterLink, TranslocoPipe],
  template: `
    <button
      type="button"
      class="user-menu__trigger"
      [cdkMenuTriggerFor]="menu"
      [attr.aria-label]="'ui.userMenu.open' | transloco: { name: name() }"
    >
      <app-avatar [name]="name()" size="sm" />
      <span class="user-menu__name">
        <span class="user-menu__full-name">{{ name() }}</span>
        <span class="user-menu__role">{{ role() }}</span>
      </span>
      <app-icon name="chevron-down" [size]="16" />
    </button>
    <ng-template #menu>
      <div class="user-menu__panel" cdkMenu>
        @for (item of items(); track item.id) {
          @if (item.link) {
            <a class="user-menu__item" cdkMenuItem [routerLink]="item.link">
              <app-icon [name]="item.icon" [size]="18" />
              {{ item.label }}
            </a>
          } @else {
            <button
              type="button"
              class="user-menu__item"
              cdkMenuItem
              (cdkMenuItemTriggered)="itemSelected.emit(item.id)"
            >
              <app-icon [name]="item.icon" [size]="18" />
              {{ item.label }}
            </button>
          }
        }
      </div>
    </ng-template>
  `,
  host: { '[class]': '"user-menu user-menu--" + theme()' },
  styles: `
    .user-menu__trigger {
      display: flex;
      align-items: center;
      gap: var(--space-10);
      padding: var(--space-4) var(--space-8);
      border: 0;
      border-radius: var(--radius-md);
      background: transparent;
      text-align: left;
    }

    .user-menu__name {
      display: flex;
      flex-direction: column;
    }

    .user-menu__full-name {
      font: var(--font-body-sm-semibold);
    }

    .user-menu__role {
      font: var(--font-caption-md);
    }

    :host(.user-menu--dark) .user-menu__trigger {
      color: var(--color-text-inverse);
    }

    :host(.user-menu--dark) .user-menu__role {
      color: var(--color-text-inverse-muted);
    }

    :host(.user-menu--dark) .user-menu__trigger:hover {
      background: var(--color-bg-inverse-subtle-hover);
    }

    :host(.user-menu--light) .user-menu__trigger {
      color: var(--color-text-primary);
    }

    :host(.user-menu--light) .user-menu__role {
      color: var(--color-text-tertiary);
    }

    :host(.user-menu--light) .user-menu__trigger:hover {
      background: var(--color-bg-hover);
    }

    .user-menu__item {
      display: flex;
      align-items: center;
      gap: var(--space-10);
      width: 100%;
      padding: var(--space-10) var(--space-12);
      border: 0;
      border-radius: var(--radius-sm);
      background: transparent;
      font: var(--font-body-sm-medium);
      color: var(--color-text-primary);
      text-align: left;
      text-decoration: none;
      cursor: pointer;
    }

    .user-menu__item:hover,
    .user-menu__item:focus-visible {
      background: var(--color-bg-hover);
      outline: none;
    }

    .user-menu__item app-icon {
      color: var(--color-icon-default);
    }

    .user-menu__panel {
      display: flex;
      flex-direction: column;
      min-width: 220px;
      margin-top: var(--space-8);
      padding: var(--space-6);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-md);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-lg);
    }
  `,
})
export class UserMenu {
  readonly name = input.required<string>();
  /** Role shown under the name ("Klient", "Pracownik", "Administrator"). */
  readonly role = input.required<string>();
  readonly theme = input<'dark' | 'light'>('dark');
  readonly items = input.required<readonly UserMenuItem[]>();
  readonly itemSelected = output<string>();
}
