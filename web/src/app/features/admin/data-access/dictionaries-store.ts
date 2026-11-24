import { computed, inject, Injectable, type Signal } from '@angular/core';
import { FleetService } from '@api/generated/fleet/fleet.service';
import {
  listEquipmentResource,
  listMakesResource,
  listModelsResource,
} from '@api/generated/fleet/fleet.resource';
import { mapResource, type DataResource } from '@shared/util/http/data-resource';
import { firstValueFrom, type Observable } from 'rxjs';
import type { DictionaryItem, DictionaryKind } from '../models/admin';

/**
 * Fleet dictionaries: makes, models of a make and equipment (read `/api/staff/fleet`, write `/api/admin/fleet`,
 * CRS-109, CRS-119). A name is unique (models within the make); an item in use cannot be deleted.
 */
@Injectable()
export class DictionariesStore {
  private readonly fleet = inject(FleetService);

  makes(): DataResource<readonly DictionaryItem[]> {
    return mapResource(listMakesResource(), (makes) =>
      makes.map(({ id, name, modelCount }) => ({ id, name, usage: modelCount })),
    );
  }

  models(makeId: Signal<number | null>): DataResource<readonly DictionaryItem[]> {
    const params = computed(() => {
      const id = makeId();
      return id === null ? undefined : { makeId: id };
    });
    return mapResource(listModelsResource(params), (models) =>
      models.map(({ id, name, carCount }) => ({ id, name, usage: carCount })),
    );
  }

  equipment(): DataResource<readonly DictionaryItem[]> {
    return mapResource(listEquipmentResource(), (items) =>
      items.map(({ id, name, carCount }) => ({ id, name, usage: carCount })),
    );
  }

  /** Adds an item; a model needs its make. */
  async create(kind: DictionaryKind, name: string, makeId: number | null = null): Promise<void> {
    const requests: Record<DictionaryKind, () => Observable<unknown>> = {
      makes: () => this.fleet.createMake({ name }),
      models: () => this.fleet.createModel({ name, makeId }),
      equipment: () => this.fleet.createEquipment({ name }),
    };
    await firstValueFrom(requests[kind]());
  }

  async rename(kind: DictionaryKind, id: number, name: string): Promise<void> {
    const requests: Record<DictionaryKind, () => Observable<unknown>> = {
      makes: () => this.fleet.renameMake(id, { name }),
      models: () => this.fleet.renameModel(id, { name }),
      equipment: () => this.fleet.renameEquipment(id, { name }),
    };
    await firstValueFrom(requests[kind]());
  }

  async delete(kind: DictionaryKind, id: number): Promise<void> {
    const requests: Record<DictionaryKind, () => Observable<unknown>> = {
      makes: () => this.fleet.deleteMake(id),
      models: () => this.fleet.deleteModel(id),
      equipment: () => this.fleet.deleteEquipment(id),
    };
    await firstValueFrom(requests[kind]());
  }
}
