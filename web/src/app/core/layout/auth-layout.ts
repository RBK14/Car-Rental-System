import { NgOptimizedImage } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Logo } from '@shared/ui/logo/logo';
import { AppPaths } from '../config/app-paths';
import { MainContent } from './main-content';
import { SkipLink } from './skip-link';

/** Layout of the sign-in and registration screens: the brand panel on the left (Figma "Brand panel") and the form. */
@Component({
  selector: 'app-auth-layout',
  imports: [Logo, MainContent, NgOptimizedImage, RouterLink, RouterOutlet, SkipLink, TranslocoPipe],
  template: `
    <app-skip-link />
    <aside class="brand">
      <img class="brand__glow" src="images/auth-glow.svg" alt="" width="1000" height="900" />
      <a class="brand__home" [routerLink]="homePath"><app-logo /></a>
      <div class="brand__middle">
        <div class="brand__photo">
          <img ngSrc="images/auth-car.jpg" alt="" fill priority />
        </div>
        <p class="brand__headline">{{ 'layout.auth.headline' | transloco }}</p>
        <p class="brand__body">{{ 'layout.auth.body' | transloco }}</p>
      </div>
      <ul class="brand__stats" role="list">
        @for (stat of stats; track stat) {
          <li class="brand__stat">
            <span class="brand__stat-value">{{
              'layout.auth.stats.' + stat + '.value' | transloco
            }}</span>
            <span class="brand__stat-label">{{
              'layout.auth.stats.' + stat + '.label' | transloco
            }}</span>
          </li>
        }
      </ul>
    </aside>
    <main appMainContent class="form-panel">
      <div class="form-panel__inner"><router-outlet /></div>
    </main>
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 620fr) minmax(0, 820fr);
      min-height: 100vh;
      background: var(--color-bg-surface);
    }

    .brand {
      position: relative;
      display: flex;
      flex-direction: column;
      justify-content: space-between;
      gap: var(--space-40);
      padding: var(--space-48) var(--space-56);
      overflow: hidden;
      background: var(--color-bg-inverse);
      color: var(--color-text-inverse);
    }

    .brand__glow {
      position: absolute;
      top: 220px;
      left: 0;
      width: 1000px;
      max-width: none;
      height: 900px;
      pointer-events: none;
    }

    .brand__home,
    .brand__middle,
    .brand__stats {
      position: relative;
    }

    .brand__home {
      align-self: flex-start;
      text-decoration: none;
      border-radius: var(--radius-sm);
    }

    .brand__middle {
      display: flex;
      flex-direction: column;
      gap: var(--space-24);
      max-width: 508px;
    }

    .brand__photo {
      position: relative;
      aspect-ratio: 508 / 300;
      overflow: hidden;
      border-radius: var(--radius-xl);
      background: var(--color-bg-photo);
    }

    .brand__photo img {
      object-fit: cover;
    }

    .brand__headline {
      font: var(--font-h1);
      letter-spacing: var(--tracking-h1);
    }

    .brand__body {
      font: var(--font-body-lg);
      color: var(--color-text-inverse-muted);
    }

    .brand__stats {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-40);
    }

    .brand__stat {
      display: flex;
      flex-direction: column;
      gap: var(--space-2);
    }

    .brand__stat-value {
      font: var(--font-h3);
      letter-spacing: var(--tracking-h3);
    }

    .brand__stat-label {
      font: var(--font-caption-md);
      color: var(--color-text-inverse-muted);
    }

    .form-panel {
      display: flex;
      align-items: center;
      justify-content: center;
      padding: var(--space-48) var(--space-24);
      outline: none;
    }

    .form-panel__inner {
      width: 100%;
      max-width: 440px;
    }

    @media (width < 960px) {
      :host {
        grid-template-columns: 1fr;
      }

      .brand {
        display: none;
      }
    }
  `,
})
export class AuthLayout {
  protected readonly homePath = AppPaths.home;
  protected readonly stats = ['categories', 'locations', 'cancellation'] as const;
}
