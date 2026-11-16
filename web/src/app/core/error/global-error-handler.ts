import { ErrorHandler, inject, Injectable, Injector } from '@angular/core';
import { ErrorMessages } from '@shared/util/errors/error-messages';
import { isApiError } from '@shared/util/http/api-error';
import { isHandledByErrorInterceptor } from '../http/error-interceptor';
import { ErrorNotifier } from './error-notifier';

/**
 * Last resort for errors nobody handled (also uncaught errors and rejections, via
 * `provideBrowserGlobalErrorListeners`): logs them and shows a generic message, never technical details.
 */
@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  // Resolved lazily: the ErrorHandler is created before most services, and an error inside one of them must still
  // reach this handler instead of failing its construction.
  private readonly injector = inject(Injector);

  handleError(error: unknown): void {
    console.error(error);

    if (isApiError(error) && isHandledByErrorInterceptor(error.status)) {
      return;
    }

    const code = isApiError(error) ? error.code : null;
    this.injector.get(ErrorNotifier).error(this.injector.get(ErrorMessages).message(code));
  }
}
