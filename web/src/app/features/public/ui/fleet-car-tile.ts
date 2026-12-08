import { CurrencyPipe } from '@angular/common';
import { Component, computed, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { CarCard } from '@shared/ui/car-card/car-card';
import type { CatalogCar } from '../models/catalog';
import { CarSpecsPipe } from './car-specs';

/**
 * A car of the fleet: its card and, on hover or keyboard focus, a panel with all its specs and equipment. With the
 * mouse the panel follows the pointer, up and to the right of it (flipped when it would leave the viewport); with the
 * keyboard it opens below the card, so it never covers the focused "Szczegóły" link. It stays while the pointer or
 * focus is in the tile and Escape hides it (WCAG 1.4.13). The panel only repeats what the details page shows, so it is
 * hidden from assistive technologies while it is not shown.
 */
/** Distance between the pointer and the panel, in pixels. */
const POINTER_GAP = 12;

@Component({
  selector: 'app-fleet-car-tile',
  imports: [CarCard, CarSpecsPipe, CurrencyPipe, TranslocoPipe],
  host: {
    '[class.is-dismissed]': 'dismissed()',
    '[class.is-pointer]': 'pointer() !== null',
    '[style.--panel-left]': 'panelLeft()',
    '[style.--panel-top]': 'panelTop()',
    '(keydown.escape)': 'dismissed.set(true)',
    '(mousemove)': 'follow($event)',
    '(mouseleave)': 'leave()',
    '(focusout)': 'dismissed.set(false)',
  },
  template: `
    @let item = car();
    <app-car-card
      [headingLevel]="2"
      [name]="item.name"
      [category]="item.category"
      [specs]="item | carSpecs"
      [price]="item.dailyRate"
      [photoUrl]="item.photoUrl"
      [link]="['/samochody', item.id]"
    />
    <div #panel class="panel">
      <dl class="panel__specs">
        <div>
          <dt>{{ 'public.fleet.category' | transloco }}</dt>
          <dd>{{ item.category }}</dd>
        </div>
        <div>
          <dt>{{ 'public.carDetails.specs.seats' | transloco }}</dt>
          <dd>{{ item.seats }}</dd>
        </div>
        <div>
          <dt>{{ 'public.carDetails.specs.transmission' | transloco }}</dt>
          <dd>{{ 'enums.Transmission.' + item.transmission | transloco }}</dd>
        </div>
        <div>
          <dt>{{ 'public.carDetails.specs.drivetrain' | transloco }}</dt>
          <dd>{{ 'enums.Drivetrain.' + item.drivetrain | transloco }}</dd>
        </div>
        <div>
          <dt>{{ 'public.carDetails.specs.fuelType' | transloco }}</dt>
          <dd>{{ 'enums.FuelType.' + item.fuelType | transloco }}</dd>
        </div>
        <div>
          <dt>{{ 'public.carDetails.rate' | transloco }}</dt>
          <dd>{{ item.dailyRate | currency: 'PLN' : 'symbol' : '1.0-2' }}</dd>
        </div>
      </dl>
      <h4 class="panel__title">{{ 'public.carDetails.equipment' | transloco }}</h4>
      @if (item.equipment.length) {
        <ul class="panel__equipment" role="list">
          @for (name of item.equipment; track name) {
            <li>{{ name }}</li>
          }
        </ul>
      } @else {
        <p class="panel__muted">{{ 'public.carDetails.noEquipment' | transloco }}</p>
      }
    </div>
  `,
  styles: `
    :host {
      position: relative;
      display: grid;
    }

    :host(:hover),
    :host(:focus-within) {
      z-index: var(--z-sticky);
    }

    .panel {
      position: absolute;
      top: calc(100% - var(--space-8));
      right: 0;
      left: 0;
      display: flex;
      flex-direction: column;
      gap: var(--space-12);
      padding: var(--space-16) var(--space-20);
      border: 1px solid var(--color-border-default);
      border-radius: var(--radius-lg);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-lg);
      opacity: 0;
      visibility: hidden;
      transition:
        opacity var(--duration-fast),
        visibility var(--duration-fast);
    }

    :host(:hover) .panel,
    :host(:focus-within) .panel {
      opacity: 1;
      visibility: visible;
    }

    :host(.is-pointer) .panel {
      top: var(--panel-top);
      right: auto;
      left: var(--panel-left);
      width: 300px;
      pointer-events: none;
    }

    :host(.is-dismissed) .panel {
      opacity: 0;
      visibility: hidden;
    }

    .panel__specs {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: var(--space-8) var(--space-16);
    }

    .panel__specs dt,
    .panel__title {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .panel__specs dd {
      font: var(--font-body-sm-medium);
    }

    .panel__equipment {
      display: flex;
      flex-wrap: wrap;
      gap: var(--space-4) var(--space-12);
      font: var(--font-body-sm);
    }

    .panel__muted {
      font: var(--font-body-sm);
      color: var(--color-text-secondary);
    }

    @media (prefers-reduced-motion: reduce) {
      .panel {
        transition: none;
      }
    }
  `,
})
export class FleetCarTile {
  readonly car = input.required<CatalogCar>();

  protected readonly dismissed = signal(false);
  /** Position of the panel next to the pointer, relative to the tile; null without a pointer (keyboard). */
  protected readonly pointer = signal<{ readonly left: number; readonly top: number } | null>(null);
  protected readonly panelLeft = computed(() => {
    const pointer = this.pointer();
    return pointer ? `${pointer.left}px` : null;
  });
  protected readonly panelTop = computed(() => {
    const pointer = this.pointer();
    return pointer ? `${pointer.top}px` : null;
  });

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly panel = viewChild.required<ElementRef<HTMLElement>>('panel');

  protected follow(event: MouseEvent): void {
    const tile = this.host.nativeElement.getBoundingClientRect();
    const { offsetWidth: width, offsetHeight: height } = this.panel().nativeElement;
    const x = event.clientX - tile.left;
    const y = event.clientY - tile.top;
    // Up and to the right of the pointer, unless that leaves the viewport.
    const fitsRight = event.clientX + POINTER_GAP + width <= window.innerWidth;
    const fitsAbove = event.clientY - POINTER_GAP - height >= 0;
    this.pointer.set({
      left: fitsRight ? x + POINTER_GAP : x - POINTER_GAP - width,
      top: fitsAbove ? y - POINTER_GAP - height : y + POINTER_GAP,
    });
  }

  protected leave(): void {
    this.pointer.set(null);
    this.dismissed.set(false);
  }
}
