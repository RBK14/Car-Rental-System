import { Component, computed, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { AuthStore } from '@core/auth/auth-store';
import { homePathFor } from '@core/auth/guards';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { applyServerErrors } from '@shared/util/forms/apply-server-errors';
import { isApiError } from '@shared/util/http/api-error';
import { safeReturnUrl } from '../data-access/return-url';

/**
 * Sign-in (Figma "08 Logowanie"). Wrong credentials and locked accounts (after failed attempts or by an
 * administrator) are shown above the form; afterwards the user goes back to `returnUrl` (e.g. the chosen car) or home.
 */
@Component({
  selector: 'app-login-page',
  imports: [Alert, Button, FieldControl, FormField, ReactiveFormsModule, RouterLink, TranslocoPipe],
  template: `
    <header class="auth__head">
      <h1 class="auth__title">{{ 'account.login.heading' | transloco }}</h1>
      <p class="auth__subtitle">{{ 'account.login.subtitle' | transloco }}</p>
    </header>

    @if (error(); as message) {
      <app-alert tone="danger">{{ message }}</app-alert>
    }

    <form class="auth__form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
      <app-form-field [label]="'account.fields.email' | transloco" leadingIcon="mail">
        <input appInput type="email" formControlName="email" autocomplete="email" />
      </app-form-field>
      <app-form-field [label]="'account.fields.password' | transloco" leadingIcon="lock">
        <input
          appInput
          type="password"
          formControlName="password"
          autocomplete="current-password"
        />
      </app-form-field>
      <button app-button type="submit" size="lg" block [loading]="submitting()">
        {{ 'account.login.submit' | transloco }}
      </button>
    </form>

    <p class="auth__switch">
      {{ 'account.login.noAccount' | transloco }}
      <a [routerLink]="paths.register" [queryParams]="returnParams()">{{
        'account.login.toRegister' | transloco
      }}</a>
    </p>
  `,
  styleUrl: './auth-page.scss',
})
export class LoginPage {
  /** Query param: where to go after signing in. */
  readonly returnUrl = input<string | null>(null);

  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly messages = inject(ErrorMessages);

  protected readonly paths = AppPaths;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly returnParams = computed(() => {
    const url = safeReturnUrl(this.returnUrl());
    return url ? { returnUrl: url } : null;
  });

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected async submit(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    try {
      await this.auth.login(this.form.getRawValue());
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
