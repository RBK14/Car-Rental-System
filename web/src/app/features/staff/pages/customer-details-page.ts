import { CurrencyPipe } from '@angular/common';
import { Component, inject, input, numberAttribute } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { PanelPaths } from '@core/config/panel-paths';
import { Avatar } from '@shared/ui/avatar/avatar';
import { Button } from '@shared/ui/button/button';
import { KeyValue } from '@shared/ui/content/content';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { Skeleton } from '@shared/ui/states/skeleton';
import { EmptyState, ErrorState } from '@shared/ui/states/states';
import { ReservationStatus } from '@shared/ui/status/status';
import { BusinessDatePipe } from '@shared/util/dates/business-time';
import { CustomersStore } from '../data-access/customers-store';

/** Customer for staff (no design in Figma): contact data and their reservations. Editing the customer is out of MVP. */
@Component({
  selector: 'app-customer-details-page',
  imports: [
    Avatar,
    BusinessDatePipe,
    Button,
    CurrencyPipe,
    EmptyState,
    ErrorState,
    KeyValue,
    PageHeader,
    ReservationStatus,
    RouterLink,
    Skeleton,
    TranslocoPipe,
  ],
  providers: [CustomersStore],
  template: `
    <div class="page">
      @if (customer.errorStatus() === 404) {
        <app-empty-state icon="user" [title]="'staff.customerDetails.notFound' | transloco">
          <a app-button variant="secondary" [routerLink]="paths.customers">
            {{ 'staff.customerDetails.back' | transloco }}
          </a>
        </app-empty-state>
      } @else if (customer.error() && !customer.value()) {
        <app-error-state (retry)="customer.reload()" />
      } @else if (customer.value(); as details) {
        <app-page-header
          [title]="details.fullName"
          [breadcrumbs]="[
            { label: 'staff.customers.heading' | transloco, link: paths.customers },
            { label: details.fullName },
          ]"
        >
          <app-avatar [name]="details.fullName" size="lg" />
        </app-page-header>
        <section class="card">
          <h2 class="card__title">{{ 'staff.customerDetails.contact' | transloco }}</h2>
          <div class="facts">
            <app-key-value
              [label]="'staff.customers.table.email' | transloco"
              [value]="details.email"
            />
            <app-key-value
              [label]="'staff.customers.table.phone' | transloco"
              [value]="details.phoneNumber ?? '—'"
            />
          </div>
        </section>
        <section class="card">
          <h2 class="card__title">
            {{
              'staff.customerDetails.reservations'
                | transloco: { count: details.reservations.length }
            }}
          </h2>
          <ul class="section-list" role="list">
            @for (item of details.reservations; track item.id) {
              <li class="section-list__item">
                <span class="section-list__text">
                  <a class="strong-link" [routerLink]="[paths.reservations, item.id]">{{
                    item.number
                  }}</a>
                  <span class="section-list__meta">
                    {{ item.startAt | businessDate: 'd MMM y, HH:mm' }} →
                    {{ item.endAt | businessDate: 'd MMM y, HH:mm' }} ·
                    {{ item.totalPrice | currency: 'PLN' : 'symbol' : '1.2-2' }}
                  </span>
                </span>
                <app-reservation-status [status]="item.status" />
              </li>
            } @empty {
              <li class="muted">{{ 'staff.customerDetails.noReservations' | transloco }}</li>
            }
          </ul>
        </section>
      } @else {
        <app-skeleton height="320px" />
      }
    </div>
  `,
  styleUrl: './panel-page.scss',
})
export class CustomerDetailsPage {
  /** Route parameter `:id`. */
  readonly id = input(undefined, { transform: numberAttribute });

  protected readonly paths = PanelPaths;
  protected readonly customer = inject(CustomersStore).details(this.id);
}
