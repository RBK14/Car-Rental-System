import { Injectable } from '@angular/core';
import { Translation, TranslocoLoader } from '@jsverse/transloco';

/**
 * Translation files are imported as code rather than fetched from `public/`, so each one becomes a lazy chunk with a
 * content hash: after a deploy browsers never serve stale texts from cache.
 */
const translations: Readonly<Record<string, () => Promise<Translation>>> = {
  pl: () => import('../../../i18n/pl.json').then((file) => file.default),
};

@Injectable({ providedIn: 'root' })
export class BundledTranslationLoader implements TranslocoLoader {
  getTranslation(lang: string): Promise<Translation> {
    const load = translations[lang];
    return load ? load() : Promise.reject(new Error(`No translation file for language "${lang}".`));
  }
}
