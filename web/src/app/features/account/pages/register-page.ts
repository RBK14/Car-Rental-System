import { Component, computed, ElementRef, inject, Injector, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
  type AbstractControl,
  type ValidationErrors,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthStore } from '@core/auth/auth-store';
import { homePathFor } from '@core/auth/guards';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { Checkbox } from '@shared/ui/checkbox/checkbox';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { applyServerErrors } from '@shared/util/forms/apply-server-errors';
import { focusFirstInvalid } from '@shared/util/forms/focus-first-invalid';
import { isApiError } from '@shared/util/http/api-error';
import { safeReturnUrl } from '../data-access/return-url';

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value as string;
  const confirm = group.get('confirmPassword')?.value as string;
  return confirm && password !== confirm ? { passwordMismatch: true } : null;
}

/**
 * Customer registration (Figma "09 Rejestracja"). The password policy is shown as a hint; the backend enforces it
 * (`Identity.PasswordTooWeak`) and its field errors land on the fields. The new customer is signed in at once.
 */
@Component({
  selector: 'app-register-page',
  imports: [
    Alert,
    Button,
    Checkbox,
    FieldControl,
    FormField,
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
  ],
  template: `
    <header class="auth__head">
      <h1 class="auth__title">{{ 'account.register.heading' | transloco }}</h1>
      <p class="auth__subtitle">{{ 'account.register.subtitle' | transloco }}</p>
    </header>

    @if (error(); as message) {
      <app-alert tone="danger">{{ message }}</app-alert>
    }

    <form class="auth__form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
      <div class="auth__row">
        <app-form-field [label]="'account.fields.firstName' | transloco">
          <input appInput formControlName="firstName" autocomplete="given-name" />
        </app-form-field>
        <app-form-field [label]="'account.fields.lastName' | transloco">
          <input appInput formControlName="lastName" autocomplete="family-name" />
        </app-form-field>
      </div>
      <app-form-field [label]="'account.fields.email' | transloco" leadingIcon="mail">
        <input appInput type="email" formControlName="email" autocomplete="email" />
      </app-form-field>
      <app-form-field [label]="'account.fields.phoneNumber' | transloco" leadingIcon="phone">
        <input appInput type="tel" formControlName="phoneNumber" autocomplete="tel" />
      </app-form-field>
      <app-form-field
        [label]="'account.fields.password' | transloco"
        leadingIcon="lock"
        [hint]="'account.register.passwordHint' | transloco"
      >
        <input appInput type="password" formControlName="password" autocomplete="new-password" />
      </app-form-field>
      <app-form-field [label]="'account.fields.confirmPassword' | transloco" leadingIcon="lock">
        <input
          appInput
          type="password"
          formControlName="confirmPassword"
          autocomplete="new-password"
        />
      </app-form-field>
      @if (mismatch()) {
        <p class="auth__error" role="alert">
          {{ 'account.register.errors.passwordMismatch' | transloco }}
        </p>
      }
      <app-checkbox
        class="auth__terms"
        formControlName="acceptTerms"
        [invalid]="termsMissing()"
        [describedBy]="termsMissing() ? 'register-terms-error' : null"
      >
        {{ 'account.register.terms' | transloco }}
        <a [routerLink]="paths.terms" target="_blank">{{
          'account.register.termsLink' | transloco
        }}</a>
      </app-checkbox>
      @if (termsMissing()) {
        <p class="auth__error" id="register-terms-error">
          {{ 'account.register.errors.termsRequired' | transloco }}
        </p>
      }
      <button app-button type="submit" size="lg" block [loading]="submitting()">
        {{ 'account.register.submit' | transloco }}
      </button>
    </form>

    <p class="auth__switch">
      {{ 'account.register.hasAccount' | transloco }}
      <a [routerLink]="paths.login" [queryParams]="returnParams()">{{
        'account.register.toLogin' | transloco
      }}</a>
    </p>
  `,
  styleUrl: './auth-page.scss',
})
export class RegisterPage {
  /** Query param: where to go after registering. */
  readonly returnUrl = input<string | null>(null);

  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly messages = inject(ErrorMessages);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly injector = inject(Injector);

  protected readonly paths = AppPaths;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly submitted = signal(false);

  protected readonly returnParams = computed(() => {
    const url = safeReturnUrl(this.returnUrl());
    return url ? { returnUrl: url } : null;
  });

  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      firstName: ['', [Validators.required, Validators.maxLength(100)]],
      lastName: ['', [Validators.required, Validators.maxLength(100)]],
      email: ['', [Validators.required, Validators.email]],
      phoneNumber: ['', Validators.required],
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', Validators.required],
      acceptTerms: [false, Validators.requiredTrue],
    },
    { validators: passwordsMatch },
  );

  // Template conditions read the (non-signal) form; its events make them recompute.
  private readonly formEvent = toSignal(this.form.events);

  protected readonly mismatch = computed(() => {
    this.formEvent();
    return this.form.hasError('passwordMismatch') && this.form.controls.confirmPassword.touched;
  });

  protected readonly termsMissing = computed(() => {
    this.formEvent();
    return this.submitted() && !this.form.controls.acceptTerms.value;
  });

  protected async submit(): Promise<void> {
    this.submitted.set(true);
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      focusFirstInvalid(this.host, this.injector);
      return;
    }
    if (this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    // Only what the backend needs (web/AGENTS.md): not the repeated password nor the terms checkbox.
    const { firstName, lastName, email, phoneNumber, password } = this.form.getRawValue();
    try {
      await this.auth.register({ firstName, lastName, email, phoneNumber, password });
      await this.router.navigateByUrl(safeReturnUrl(this.returnUrl()) ?? homePathFor(this.auth));
    } catch (error) {
      if (!isApiError(error)) {
        throw error;
      }
      const unmatched = applyServerErrors(this.form, error);
      this.error.set(unmatched.length ? this.messages.message(unmatched[0]) : null);
    } finally {
      this.submitting.set(false);
    }
  }
}
