import { Component, computed, inject, signal, viewChild } from '@angular/core';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { ConfirmDialog } from '@shared/ui/dialog/confirm-dialog';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ToastService } from '@shared/ui/toast/toast';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { DictionariesStore } from '../data-access/dictionaries-store';
import type { DictionaryItem, DictionaryKind } from '../models/admin';
import { DictionaryCard, type RenameEvent } from '../ui/dictionary-card';

/**
 * Fleet dictionaries (Figma "Administrator 02"): makes, the models of the chosen make and equipment. Names are unique
 * (`Fleet.*NameTaken`); an item in use cannot be deleted (`Fleet.DictionaryItemInUse`).
 */
@Component({
  selector: 'app-dictionaries-page',
  imports: [DictionaryCard, PageHeader, TranslocoPipe],
  providers: [DictionariesStore],
  template: `
    <div class="page">
      <app-page-header
        [title]="'admin.dictionaries.heading' | transloco"
        [subtitle]="'admin.dictionaries.subtitle' | transloco"
      />
      <div class="page__grid page__grid--3">
        <app-dictionary-card
          #makesCard
          [title]="'admin.dictionaries.makes.title' | transloco"
          [subtitle]="'admin.dictionaries.makes.subtitle' | transloco"
          [addLabel]="'admin.dictionaries.makes.add' | transloco"
          usageLabel="admin.dictionaries.makes.usage"
          [items]="makes.value() ?? []"
          [loading]="makes.isLoading() && !makes.value()"
          [busy]="busy() === 'makes'"
          [error]="errors().makes"
          [selectable]="true"
          [selectedId]="makeId()"
          (selected)="makeId.set($event.id)"
          (added)="add('makes', $event)"
          (renamed)="rename('makes', $event)"
          (deleted)="delete('makes', $event)"
        />
        <app-dictionary-card
          #modelsCard
          [title]="modelsTitle()"
          [addLabel]="'admin.dictionaries.models.add' | transloco"
          usageLabel="admin.dictionaries.models.usage"
          [items]="models.value() ?? []"
          [loading]="makeId() !== null && models.isLoading() && !models.value()"
          [busy]="busy() === 'models'"
          [error]="errors().models"
          [disabled]="makeId() === null"
          [disabledText]="'admin.dictionaries.models.chooseMake' | transloco"
          (added)="add('models', $event)"
          (renamed)="rename('models', $event)"
          (deleted)="delete('models', $event)"
        />
        <app-dictionary-card
          #equipmentCard
          [title]="'admin.dictionaries.equipment.title' | transloco"
          [subtitle]="'admin.dictionaries.equipment.subtitle' | transloco"
          [addLabel]="'admin.dictionaries.equipment.add' | transloco"
          usageLabel="admin.dictionaries.equipment.usage"
          [items]="equipment.value() ?? []"
          [loading]="equipment.isLoading() && !equipment.value()"
          [busy]="busy() === 'equipment'"
          [error]="errors().equipment"
          (added)="add('equipment', $event)"
          (renamed)="rename('equipment', $event)"
          (deleted)="delete('equipment', $event)"
        />
      </div>
    </div>
  `,
  styleUrl: './admin-page.scss',
})
export class DictionariesPage {
  private readonly store = inject(DictionariesStore);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmDialog);

  protected readonly makeId = signal<number | null>(null);
  protected readonly makes = this.store.makes();
  protected readonly models = this.store.models(this.makeId);
  protected readonly equipment = this.store.equipment();

  protected readonly busy = signal<DictionaryKind | null>(null);
  protected readonly errors = signal<Record<DictionaryKind, string | null>>({
    makes: null,
    models: null,
    equipment: null,
  });

  private readonly makesCard = viewChild.required<DictionaryCard>('makesCard');
  private readonly modelsCard = viewChild.required<DictionaryCard>('modelsCard');
  private readonly equipmentCard = viewChild.required<DictionaryCard>('equipmentCard');
  private readonly cards: Record<DictionaryKind, () => DictionaryCard> = {
    makes: () => this.makesCard(),
    models: () => this.modelsCard(),
    equipment: () => this.equipmentCard(),
  };

  protected readonly modelsTitle = computed(() => {
    const make = this.makes.value()?.find((item) => item.id === this.makeId());
    return make
      ? this.transloco.translate('admin.dictionaries.models.titleOf', { make: make.name })
      : this.transloco.translate('admin.dictionaries.models.title');
  });

  protected async add(kind: DictionaryKind, name: string): Promise<void> {
    const ok = await this.run(kind, () => this.store.create(kind, name, this.makeId()), 'added');
    if (ok) {
      this.cards[kind]().clearNew();
    }
  }

  protected async rename(kind: DictionaryKind, { item, name }: RenameEvent): Promise<void> {
    const ok = await this.run(kind, () => this.store.rename(kind, item.id, name), 'renamed');
    if (ok) {
      this.cards[kind]().finishRename();
    }
  }

  protected async delete(kind: DictionaryKind, item: DictionaryItem): Promise<void> {
    const confirmed = await this.confirm.open({
      title: this.transloco.translate('admin.dictionaries.deleteDialog.title', { name: item.name }),
      message: this.transloco.translate('admin.dictionaries.deleteDialog.message'),
      confirmLabel: this.transloco.translate('admin.dictionaries.deleteDialog.confirm'),
      tone: 'danger',
    });
    if (!confirmed) {
      return;
    }
    const ok = await this.run(kind, () => this.store.delete(kind, item.id), 'deleted');
    if (ok && kind === 'makes' && this.makeId() === item.id) {
      this.makeId.set(null);
    }
  }

  private async run(
    kind: DictionaryKind,
    action: () => Promise<void>,
    success: string,
  ): Promise<boolean> {
    this.busy.set(kind);
    this.errors.update((errors) => ({ ...errors, [kind]: null }));
    const result = await runAction(action, this.messages);
    this.busy.set(null);
    if (result.ok) {
      this.toast.success(this.transloco.translate(`admin.dictionaries.toast.${success}`));
    } else {
      this.errors.update((errors) => ({ ...errors, [kind]: result.message }));
    }
    // Counts of uses change with the other dictionaries (a new model counts for its make).
    this.makes.reload();
    this.models.reload();
    this.equipment.reload();
    return result.ok;
  }
}
