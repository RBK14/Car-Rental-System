import { InjectionToken, type Signal } from '@angular/core';

/** What a form field tells the control inside it. */
export interface FormFieldContext {
  readonly controlId: string;
  readonly describedBy: Signal<string | null>;
}

export const FORM_FIELD = new InjectionToken<FormFieldContext>('FORM_FIELD');
