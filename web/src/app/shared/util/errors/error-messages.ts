import { inject, Injectable } from '@angular/core';
import { TranslocoService } from '@jsverse/transloco';
import { ClientErrorCodes } from '../http/api-error';

/**
 * Texts for error codes. Each code (`Identity.EmailTaken`) has its text under `errors.<code>` in the translation
 * file, so the translation file mirrors the error catalogue of the backend.
 */
@Injectable({ providedIn: 'root' })
export class ErrorMessages {
  private readonly transloco = inject(TranslocoService);

  /** Text for an error code; unknown codes get the generic text, so users never see raw codes. */
  message(code: string | null | undefined): string {
    if (code) {
      const key = `errors.${code}`;
      const text = this.transloco.translate(key);
      if (text !== key) {
        return text;
      }
    }

    return this.transloco.translate(`errors.${ClientErrorCodes.unexpected}`);
  }
}
