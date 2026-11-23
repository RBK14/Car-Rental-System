import {
  type AfterContentInit,
  computed,
  DestroyRef,
  Directive,
  ElementRef,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NgControl, type ValidationErrors } from '@angular/forms';
import { FORM_FIELD } from './form-field-context';

/** State of the bound form control that the field shows (errors after the user touched or changed the control). */
export interface FieldControlState {
  readonly errors: ValidationErrors | null;
  readonly showError: boolean;
  readonly disabled: boolean;
}

/**
 * Native `input`, `select` or `textarea` inside `app-form-field`: gets the id, `aria-describedby` and `aria-invalid`
 * of the field and the field's styles. Works with Reactive Forms (`formControlName`, `[formControl]`).
 */
@Directive({
  selector: 'input[appInput], select[appInput], textarea[appInput]',
  host: {
    class: 'field-control',
    '[id]': 'field?.controlId ?? null',
    '[attr.aria-describedby]': 'field?.describedBy() ?? null',
    '[attr.aria-invalid]': 'state().showError || null',
  },
})
export class FieldControl implements AfterContentInit {
  protected readonly field = inject(FORM_FIELD, { optional: true });
  private readonly ngControl = inject(NgControl, { optional: true, self: true });
  private readonly destroyRef = inject(DestroyRef);
  readonly element =
    inject<ElementRef<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>>(ElementRef);

  private readonly snapshot = signal<FieldControlState>({
    errors: null,
    showError: false,
    disabled: false,
  });

  readonly state = this.snapshot.asReadonly();
  readonly tag = computed(() => this.element.nativeElement.tagName.toLowerCase());

  // The control of `formControlName` exists only after its directive initialised, so subscribe after content init.
  ngAfterContentInit(): void {
    const control = this.ngControl?.control;
    if (!control) {
      return;
    }

    const update = () =>
      this.snapshot.set({
        errors: control.errors,
        showError: control.invalid && (control.touched || control.dirty),
        disabled: control.disabled,
      });

    update();
    control.events.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(update);
  }
}
