import { EnvironmentProviders, importProvidersFrom } from '@angular/core';
import { TranslocoTestingModule } from '@jsverse/transloco';
import pl from '../i18n/pl.json';

/** Transloco with the real Polish texts, loaded synchronously, for component and service tests. */
export function provideI18nTesting(): EnvironmentProviders {
  return importProvidersFrom(
    TranslocoTestingModule.forRoot({
      langs: { pl },
      translocoConfig: { availableLangs: ['pl'], defaultLang: 'pl' },
      preloadLangs: true,
    }),
  );
}
