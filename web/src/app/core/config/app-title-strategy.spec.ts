import { importProvidersFrom } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { provideRouter, TitleStrategy } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { TranslocoTestingModule } from '@jsverse/transloco';
import { AppTitleStrategy } from './app-title-strategy';

describe('AppTitleStrategy', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        importProvidersFrom(
          TranslocoTestingModule.forRoot({
            langs: {
              pl: {
                app: { name: 'Wypożyczalnia', description: 'Wynajem samochodów online' },
                cars: { title: 'Samochody' },
              },
            },
            translocoConfig: { availableLangs: ['pl'], defaultLang: 'pl' },
            preloadLangs: true,
          }),
        ),
        provideRouter([
          { path: 'samochody', title: 'cars.title', children: [] },
          { path: 'bez-tytulu', children: [] },
        ]),
        { provide: TitleStrategy, useClass: AppTitleStrategy },
      ],
    });
  });

  it('translates the route title key and adds the app name', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/samochody');

    expect(TestBed.inject(Title).getTitle()).toBe('Samochody | Wypożyczalnia');
  });

  it('uses the app name alone for routes without a title', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/bez-tytulu');

    expect(TestBed.inject(Title).getTitle()).toBe('Wypożyczalnia');
  });

  it('sets the page description', async () => {
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/samochody');

    expect(TestBed.inject(Meta).getTag('name="description"')?.content).toBe(
      'Wynajem samochodów online',
    );
  });
});
