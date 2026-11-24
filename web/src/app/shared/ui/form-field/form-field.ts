import { Component, computed, contentChild, forwardRef, inject, input } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { SERVER_ERROR_KEY } from '@shared/util/forms/apply-server-errors';
import { Icon } from '../icon/icon';
import type { IconName } from '../icon/icon-name';
import { FieldControl } from './field-control';
import { FORM_FIELD, type FormFieldContext } from './form-field-context';

let nextId = 0;

/** Validators with their own text under `ui.formField.errors`; their error object is passed as parameters. */
const CLIENT_ERRORS = ['required', 'email', 'minlength', 'maxlength', 'min', 'max', 'pattern'];

/**
 * Form field ("Input" and "Textarea" in Figma): label, control, hint and error, with the states Default, Focus,
 * Error and Disabled. The control is a native element with `appInput`. The error text comes from the control's
 * errors: a server error code (`applyServerErrors`) or a validator with a text in `ui.formField.errors`.
 */
@Component({
  selector: 'app-form-field',
  imports: [Icon],
  providers: [{ provide: FORM_FIELD, useExisting: forwardRef(() => FormField) }],
  template: `
    <label class="form-field__label" [for]="controlId">{{ label() }}</label>
    <div
      class="form-field__box"
      [class.form-field__box--error]="control()?.state()?.showError"
      [class.form-field__box--disabled]="control()?.state()?.disabled"
      [class.form-field__box--multiline]="control()?.tag() === 'textarea'"
    >
      @if (leadingIcon(); as icon) {
        <app-icon class="form-field__icon" [name]="icon" [size]="18" />
      }
      <ng-content />
      @if (trailingIcon() ?? (control()?.tag() === 'select' ? 'chevron-down' : null); as icon) {
        <app-icon class="form-field__icon form-field__icon--trailing" [name]="icon" [size]="18" />
      }
    </div>
    @if (errorText(); as error) {
      <p class="form-field__message form-field__message--error" [id]="errorId">{{ error }}</p>
    } @else if (hint(); as text) {
      <p class="form-field__message" [id]="hintId">{{ text }}</p>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--space-6);
      min-width: 0;
    }

    .form-field__label {
      font: var(--font-label-md);
      color: var(--color-text-primary);
    }

    .form-field__box {
      position: relative;
      display: flex;
      align-items: center;
      gap: var(--space-10);
      height: 46px;
      padding-inline: var(--space-14);
      border: 1px solid var(--color-border-strong);
      border-radius: var(--radius-md);
      background: var(--color-bg-surface);
      box-shadow: var(--shadow-xs);
      color: var(--color-icon-default);
      transition:
        border-color var(--duration-fast) var(--easing-standard),
        box-shadow var(--duration-fast) var(--easing-standard);
    }

    .form-field__box:focus-within {
      border-color: var(--color-border-brand);
      box-shadow: var(--shadow-focus-brand);
    }

    .form-field__box--error,
    .form-field__box--error:focus-within {
      border-color: var(--color-border-danger);
    }

    .form-field__box--error:focus-within {
      box-shadow: var(--shadow-focus-danger);
    }

    .form-field__box--disabled {
      border-color: var(--color-border-default);
      background: var(--color-bg-subtle);
      box-shadow: none;
    }

    .form-field__box--multiline {
      align-items: flex-start;
      height: auto;
      min-height: 112px;
      padding-block: var(--space-12);
    }

    .form-field__icon--trailing {
      pointer-events: none;
    }

    .form-field__message {
      font: var(--font-caption-md);
      color: var(--color-text-tertiary);
    }

    .form-field__message--error {
      color: var(--color-text-danger);
    }
  `,
})
export class FormField implements FormFieldContext {
  readonly label = input.required<string>();
  readonly hint = input<string | null>(null);
  readonly leadingIcon = input<IconName | null>(null);
  readonly trailingIcon = input<IconName | null>(null);

  private readonly messages = inject(ErrorMessages);
  private readonly transloco = inject(TranslocoService);

  private readonly id = ++nextId;
  readonly controlId = `field-${this.id}`;
  protected readonly hintId = `field-${this.id}-hint`;
  protected readonly errorId = `field-${this.id}-error`;

  protected readonly control = contentChild(FieldControl);

  protected readonly errorText = computed(() => {
    const state = this.control()?.state();
    if (!state?.showError || !state.errors) {
      return null;
    }

    const serverCode = state.errors[SERVER_ERROR_KEY] as string | undefined;
    if (serverCode) {
      return this.messages.message(serverCode);
    }

    const key = CLIENT_ERRORS.find((name) => name in state.errors!);
    const params = key ? state.errors[key] : null;
    return this.transloco.translate(
      `ui.formField.errors.${key ?? 'invalid'}`,
      typeof params === 'object' && params !== null ? params : {},
    );
  });

  readonly describedBy = computed(() =>
    this.errorText() ? this.errorId : this.hint() ? this.hintId : null,
  );
}
