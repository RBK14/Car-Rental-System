import { inject, Injectable } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { TranslocoService } from '@jsverse/transloco';

/**
 * Sets the browser tab title to "<route title> | <app name>". Route `title`s are translation keys
 * (e.g. `title: 'cars.list.title'`); routes without a title show just the app name. Also keeps the page description
 * (`<meta name="description">`, shown by search engines) in step with the translations.
 */
@Injectable({ providedIn: 'root' })
export class AppTitleStrategy extends TitleStrategy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly transloco = inject(TranslocoService);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    const appName = this.transloco.translate('app.name');
    const titleKey = this.buildTitle(snapshot);

    this.title.setTitle(titleKey ? `${this.transloco.translate(titleKey)} | ${appName}` : appName);
    this.meta.updateTag({
      name: 'description',
      content: this.transloco.translate<string>('app.description'),
    });
  }
}
