import { inject, Pipe, type PipeTransform } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import type { Role } from '../auth/current-user';

/** Name of the user's main role ("Administrator", "Pracownik", "Klient") for the user menu and the panel. */
@Pipe({ name: 'roleLabel' })
export class RoleLabelPipe implements PipeTransform {
  private readonly transloco = inject(TranslocoService);

  transform(roles: readonly Role[]): string {
    const role: Role = roles.includes('Admin')
      ? 'Admin'
      : roles.includes('Staff')
        ? 'Staff'
        : 'Customer';
    return this.transloco.translate(`enums.Role.${role}`);
  }
}
