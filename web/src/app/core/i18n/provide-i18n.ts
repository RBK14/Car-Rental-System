import {
  EnvironmentProviders,
  inject,
  isDevMode,
  provideAppInitializer,
  Provider,
} from '@angular/core';
import { provideTransloco, TranslocoService } from '@jsverse/transloco';
import { firstValueFrom } from 'rxjs';
import { BundledTranslationLoader } from './bundled-translation-loader';

export const DEFAULT_LANG = 'pl';

/**
 * Transloco with all UI texts in `src/i18n/<lang>.json`. The default language is loaded before the first render, so
 * templates never flash keys and `translate()` can be called synchronously in services.
 */
export function provideI18n(): (Provider | EnvironmentProviders)[] {
  return [
    provideTransloco({
      config: {
        availableLangs: [DEFAULT_LANG],
        defaultLang: DEFAULT_LANG,
        fallbackLang: DEFAULT_LANG,
        reRenderOnLangChange: false,
        prodMode: !isDevMode(),
        missingHandler: { logMissingKey: true },
      },
      loader: BundledTranslationLoader,
    }),
    provideAppInitializer(() => firstValueFrom(inject(TranslocoService).load(DEFAULT_LANG))),
  ];
}
