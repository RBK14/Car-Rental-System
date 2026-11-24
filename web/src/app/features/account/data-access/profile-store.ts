import { computed, inject, Injectable } from '@angular/core';
import { AuthService as AccountService } from '@api/draft/auth/auth.service';
import { AuthStore } from '@core/auth/auth-store';
import { firstValueFrom } from 'rxjs';
import type { Profile } from '../models/my-reservations';

/** The customer's account data: read from the session, saved with `PUT /api/auth/me` (draft until CRS-113). */
@Injectable()
export class ProfileStore {
  private readonly auth = inject(AuthStore);
  private readonly account = inject(AccountService);

  readonly profile = computed<Profile | null>(() => {
    const user = this.auth.user();
    return user
      ? {
          firstName: user.firstName,
          lastName: user.lastName,
          email: user.email,
          phoneNumber: user.phoneNumber,
        }
      : null;
  });

  /** Saves the name and phone, then reads the session again so every screen shows the new data. */
  async save(change: { firstName: string; lastName: string; phoneNumber: string }): Promise<void> {
    await firstValueFrom(this.account.updateProfile(change));
    await this.auth.refresh();
  }
}
