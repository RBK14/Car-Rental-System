import { Component, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslocoPipe } from '@jsverse/transloco';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { IconButton } from '@shared/ui/icon-button/icon-button';
import { Skeleton } from '@shared/ui/states/skeleton';
import type { DictionaryItem } from '../models/admin';

export interface RenameEvent {
  readonly item: DictionaryItem;
  readonly name: string;
}

/**
 * Card of one fleet dictionary (Figma "Administrator 02"): "Dodaj", the items with their number of uses, renaming in
 * place and deleting. Presentational: the page performs the operations and passes back the error text.
 */
@Component({
  selector: 'app-dictionary-card',
  imports: [
    Alert,
    Button,
    FieldControl,
    FormField,
    IconButton,
    ReactiveFormsModule,
    Skeleton,
    TranslocoPipe,
  ],
  template: `
    <h2 class="card__title">{{ title() }}</h2>
    @if (subtitle(); as text) {
      <p class="card__subtitle">{{ text }}</p>
    }

    @if (disabled()) {
      <p class="muted">{{ disabledText() }}</p>
    } @else {
      <form class="form__inline" (submit)="$event.preventDefault(); add()" novalidate>
        <app-form-field [label]="addLabel()">
          <input appInput [formControl]="newName" autocomplete="off" />
        </app-form-field>
        <button app-button variant="secondary" type="submit" [loading]="busy()">
          {{ 'admin.dictionaries.add' | transloco }}
        </button>
      </form>
    }

    @if (error(); as message) {
      <app-alert tone="danger">{{ message }}</app-alert>
    }

    @if (loading()) {
      <div class="items" role="status" [attr.aria-label]="'common.loading' | transloco">
        @for (row of [1, 2, 3]; track row) {
          <app-skeleton height="36px" />
        }
      </div>
    } @else if (!disabled()) {
      @if (items().length) {
        <ul class="items" role="list">
          @for (item of items(); track item.id) {
            <li class="item" [class.item--selected]="item.id === selectedId()">
              @if (editingId() === item.id) {
                <form
                  class="form__inline item__edit"
                  (submit)="$event.preventDefault(); saveRename(item)"
                  novalidate
                >
                  <app-form-field
                    [label]="'admin.dictionaries.newName' | transloco: { name: item.name }"
                  >
                    <input appInput [formControl]="editName" autocomplete="off" />
                  </app-form-field>
                  <button app-button size="sm" type="submit">
                    {{ 'common.save' | transloco }}
                  </button>
                  <button
                    app-button
                    variant="ghost"
                    size="sm"
                    type="button"
                    (click)="editingId.set(null)"
                  >
                    {{ 'common.cancel' | transloco }}
                  </button>
                </form>
              } @else {
                @if (selectable()) {
                  <button
                    class="item__name"
                    type="button"
                    [attr.aria-pressed]="item.id === selectedId()"
                    (click)="selected.emit(item)"
                  >
                    {{ item.name }}
                  </button>
                } @else {
                  <span class="item__name">{{ item.name }}</span>
                }
                <span class="item__usage">{{
                  usageLabel() | transloco: { count: item.usage }
                }}</span>
                <button
                  app-icon-button
                  type="button"
                  icon="pencil"
                  variant="ghost"
                  (click)="startRename(item)"
                >
                  {{ 'admin.dictionaries.renameOf' | transloco: { name: item.name } }}
                </button>
                <button
                  app-icon-button
                  type="button"
                  icon="trash"
                  variant="ghost"
                  (click)="deleted.emit(item)"
                >
                  {{ 'admin.dictionaries.deleteOf' | transloco: { name: item.name } }}
                </button>
              }
            </li>
          }
        </ul>
      } @else {
        <p class="muted">{{ 'admin.dictionaries.empty' | transloco }}</p>
      }
    }
  `,
  styleUrl: '../pages/admin-page.scss',
  host: { class: 'card' },
})
export class DictionaryCard {
  readonly title = input.required<string>();
  readonly subtitle = input<string | null>(null);
  readonly addLabel = input.required<string>();
  /** Key of the usage text with `{{ count }}` (e.g. "{{ count }} modeli"). */
  readonly usageLabel = input.required<string>();
  readonly items = input<readonly DictionaryItem[]>([]);
  readonly loading = input(false);
  readonly busy = input(false);
  readonly error = input<string | null>(null);
  readonly selectable = input(false);
  readonly selectedId = input<number | null>(null);
  /** The dictionary cannot be used yet (models before choosing a make). */
  readonly disabled = input(false);
  readonly disabledText = input<string | null>(null);

  readonly added = output<string>();
  readonly renamed = output<RenameEvent>();
  readonly deleted = output<DictionaryItem>();
  readonly selected = output<DictionaryItem>();

  protected readonly newName = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(100)],
  });
  protected readonly editName = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(100)],
  });
  protected readonly editingId = signal<number | null>(null);

  /** Clears the "Dodaj" field after the page added the item. */
  clearNew(): void {
    this.newName.reset();
  }

  /** Leaves renaming after the page saved the name. */
  finishRename(): void {
    this.editingId.set(null);
  }

  protected add(): void {
    this.newName.markAsTouched();
    if (this.newName.valid) {
      this.added.emit(this.newName.value.trim());
    }
  }

  protected startRename(item: DictionaryItem): void {
    this.editName.reset(item.name);
    this.editingId.set(item.id);
  }

  protected saveRename(item: DictionaryItem): void {
    this.editName.markAsTouched();
    if (this.editName.valid) {
      this.renamed.emit({ item, name: this.editName.value.trim() });
    }
  }
}
