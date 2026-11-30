import { computed, Injectable, type Signal } from '@angular/core';
import {
  getCustomerResource,
  listCustomersResource,
} from '@api/generated/customers/customers.resource';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { toPageParams, type ListQuery } from '@shared/util/list/list-query';
import type { PageResult } from '@shared/util/paging/page';
import type { CustomerDetails, CustomerFilters, CustomerListItem } from '../models/reservations';

function fullName(dto: { firstName: string; lastName: string }): string {
  return `${dto.firstName} ${dto.lastName}`.trim();
}

/**
 * Customers for staff (`/api/staff/customers`): list with search, reservation figures (CRS-113) and the debt filter
 * (CRS-118), and the details with reservations.
 */
@Injectable()
export class CustomersStore {
  list(query: Signal<ListQuery<CustomerFilters>>): DataResource<PageResult<CustomerListItem>> {
    const params = computed(() => {
      const value = query();
      return {
        ...toPageParams(value),
        search: value.filters.search ?? undefined,
        hasBalance: value.filters.hasBalance || undefined,
      };
    });
    return mapResource(listCustomersResource(params), (page) => ({
      ...page,
      items: page.items.map((dto) => ({
        id: dto.id,
        fullName: fullName(dto),
        email: dto.email,
        phoneNumber: dto.phoneNumber,
        reservationCount: dto.reservationCount,
        lastReservationAt: dto.lastReservationAt,
        outstandingBalance: dto.outstandingBalance,
      })),
    }));
  }

  details(id: Signal<number | undefined>): DataResource<CustomerDetails> {
    return mapResource(getCustomerResource(id), (dto) => ({
      id: dto.id,
      fullName: fullName(dto),
      email: dto.email,
      phoneNumber: dto.phoneNumber,
      reservations: dto.reservations,
    }));
  }
}
