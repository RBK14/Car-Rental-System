import { Component, effect, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { AppPaths } from '@core/config/app-paths';
import { Alert } from '@shared/ui/alert/alert';
import { Button } from '@shared/ui/button/button';
import { FieldControl } from '@shared/ui/form-field/field-control';
import { FormField } from '@shared/ui/form-field/form-field';
import { PageHeader } from '@shared/ui/page-header/page-header';
import { ToastService } from '@shared/ui/toast/toast';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { runAction } from '@shared/util/http/run-action';
import { ProfileStore } from '../data-access/profile-store';
import { safeReturnUrl } from '../data-access/return-url';

/**
 * "Moje konto" (Figma "15"): first name, last name and phone of the account (CRS-113); the e-mail is read-only. The
 * booking uses these data as the driver's (Notion decision), so it links here and comes back with `returnUrl`.
 */
@Component({
  selector: 'app-profile-page',
  imports: [
    Alert,
    Button,
    FieldControl,
    FormField,
    PageHeader,
    ReactiveFormsModule,
    RouterLink,
    TranslocoPipe,
  ],
  providers: [ProfileStore],
  template: `
    <div class="container page page--narrow">
      <app-page-header
        [title]="'account.profile.heading' | transloco"
        [subtitle]="'account.profile.subtitle' | transloco"
      >
        <a app-button variant="secondary" [routerLink]="paths.myReservations">
          {{ 'account.profile.myReservations' | transloco }}
        </a>
      </app-page-header>
      <form class="card form" [formGroup]="form" (ngSubmit)="save()" novalidate>
        @if (error(); as message) {
          <app-alert tone="danger">{{ message }}</app-alert>
        }
        <div class="form__row">
          <app-form-field [label]="'account.fields.firstName' | transloco">
            <input appInput formControlName="firstName" autocomplete="given-name" />
          </app-form-field>
          <app-form-field [label]="'account.fields.lastName' | transloco">
            <input appInput formControlName="lastName" autocomplete="family-name" />
          </app-form-field>
        </div>
        <app-form-field [label]="'account.fields.phoneNumber' | transloco" leadingIcon="phone">
          <input appInput type="tel" formControlName="phoneNumber" autocomplete="tel" />
        </app-form-field>
        <app-form-field
          [label]="'account.fields.email' | transloco"
          leadingIcon="mail"
          [hint]="'account.profile.emailHint' | transloco"
        >
          <input appInput type="email" [value]="email()" readonly />
        </app-form-field>
        <div class="form__actions">
          <button app-button type="submit" [loading]="saving()">
            {{ 'common.save' | transloco }}
          </button>
        </div>
      </form>
    </div>
  `,
  styleUrl: './account-page.scss',
})
export class ProfilePage {
  /** Query param: where to come back after saving (e.g. the booking summary). */
  readonly returnUrl = input<string | null>(null);

  private readonly store = inject(ProfileStore);
  private readonly router = inject(Router);
  private readonly transloco = inject(TranslocoService);
  private readonly messages = inject(ErrorMessages);
  private readonly toast = inject(ToastService);

  protected readonly paths = AppPaths;
  protected readonly email = signal('');
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(NonNullableFormBuilder).group({
    firstName: ['', [Validators.required, Validators.maxLength(100)]],
    lastName: ['', [Validators.required, Validators.maxLength(100)]],
    phoneNumber: ['', [Validators.required, Validators.maxLength(20)]],
  });

  constructor() {
    effect(() => {
      const profile = this.store.profile();
      if (profile && this.form.pristine) {
        this.form.reset({
          firstName: profile.firstName,
          lastName: profile.lastName,
          phoneNumber: profile.phoneNumber ?? '',
        });
        this.email.set(profile.email);
      }
    });
  }

  protected async save(): Promise<void> {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.saving()) {
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    const value = this.form.getRawValue();
    const result = await runAction(
      () =>
        this.store.save({
          firstName: value.firstName.trim(),
          lastName: value.lastName.trim(),
          phoneNumber: value.phoneNumber.trim(),
        }),
      this.messages,
      this.form,
    );
    this.saving.set(false);
    if (!result.ok) {
      this.error.set(result.message);
      return;
    }
    this.form.markAsPristine();
    this.toast.success(this.transloco.translate('account.profile.saved'));
    const back = safeReturnUrl(this.returnUrl());
    if (back) {
      await this.router.navigateByUrl(back);
    }
  }
}
