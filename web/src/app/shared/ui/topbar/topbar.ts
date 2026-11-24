import { Component } from '@angular/core';

/**
 * Top bar of the panel ("Topbar" in Figma): the date on the left (slot `[topbarStart]`) and the signed-in user on the
 * right (slot `[topbarEnd]`). No global search, as in the design.
 */
@Component({
  selector: 'app-topbar',
  template: `
    <div class="topbar__start"><ng-content select="[topbarStart]" /></div>
    <div class="topbar__end"><ng-content select="[topbarEnd]" /></div>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: var(--space-16);
      height: var(--navbar-height);
      padding-inline: var(--space-32);
      border-bottom: 1px solid var(--color-border-default);
      background: var(--color-bg-surface);
    }

    .topbar__start {
      font: var(--font-body-sm-medium);
      color: var(--color-text-secondary);
    }

    .topbar__end {
      display: flex;
      align-items: center;
      gap: var(--space-12);
    }
  `,
})
export class Topbar {}
